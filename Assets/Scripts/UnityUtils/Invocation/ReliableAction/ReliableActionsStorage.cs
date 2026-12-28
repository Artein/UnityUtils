using System;
using System.Collections.Generic;
using System.Text;
using JetBrains.Annotations;
using UnityEngine.Assertions;
using UnityUtils.Extensions;
using UnityUtils.UnityApi;

namespace UnityUtils.Invocation.ReliableAction
{
    public class ReliableActionsStorage : IReliableActionsStorage
    {
        private readonly IPlayerPrefsUnityApi _playerPrefs;
        private readonly List<IReliableAction> _newActions; // saved in the slots after _fallbackActionGuids

        // Type-guids of actions from previous runs, indexed by save slots. A removed action leaves a free slot (null), because
        // the data of the actions after it can't be moved: only an action itself knows what it saved.
        // Free slots go away as soon as no action from a previous run is saved after them
        private readonly List<Guid?> _fallbackActionGuids;

        private const string BaseSaveKey = "UU_ReliableActionsStorage";
        private const string CountSaveKey = BaseSaveKey + "_Count";
        private readonly List<string> _slottedBaseSaveKeys;
        private readonly List<string> _slottedGuidSaveKeys;
        private readonly StringBuilder _stringBuilder = new(50);

        public IReadOnlyList<IReliableAction> NewActions => _newActions;

        public ReliableActionsStorage(int capacity = 10) : this(new PlayerPrefsUnityApi(), capacity)
        {
        }

        public ReliableActionsStorage(IPlayerPrefsUnityApi playerPrefs, int capacity = 10)
        {
            _playerPrefs = playerPrefs;
            _newActions = new List<IReliableAction>(capacity);
            _slottedBaseSaveKeys = new List<string>(capacity);
            _slottedGuidSaveKeys = new List<string>(capacity);

            LoadAllActionGuids(out _fallbackActionGuids);
        }

        public void Add(IReliableAction action)
        {
            Assert.IsFalse(_newActions.Contains(action));
            _newActions.Add(action);

            SaveSlotsCount();
            SaveAction(GetNewActionSaveSlot(_newActions.Count - 1), action);
            _playerPrefs.Save();
        }

        public bool Remove(IReliableAction action)
        {
            var index = _newActions.IndexOf(action);

            if (index == -1)
            {
                return false;
            }

            // TODO Performance: Find better way instead of re-saving all new actions. Any IO is super slow
            DeleteNewActionsSaves();
            _newActions.RemoveAt(index);
            SaveNewActions();
            return true;
        }

        public void Clear()
        {
            DeleteNewActionsSaves();
            _newActions.Clear();

            // The data of these actions stays until another action overwrites it, see _fallbackActionGuids
            for (var saveSlot = 0; saveSlot < _fallbackActionGuids.Count; saveSlot += 1)
            {
                _playerPrefs.DeleteKey(GetActionSaveKey_Guid(saveSlot));
            }

            _fallbackActionGuids.Clear();
            _playerPrefs.DeleteKey(CountSaveKey);
            _playerPrefs.Save();
        }

        public IList<IReliableAction> CreateAndTake(IFallbackInvoker invoker, IReliableActionFallbackInstantiator instantiator)
        {
            var takenActions = new List<IReliableAction>();
            var takenSaveSlots = new List<int>();

            // 1. Load actions from previous runs, supported by invoker via comparing type-guids.
            // Nothing is removed until all of them are loaded, so an exception here loses no action
            for (var saveSlot = 0; saveSlot < _fallbackActionGuids.Count; saveSlot += 1)
            {
                var typeGuid = _fallbackActionGuids[saveSlot];

                if (typeGuid.HasValue && invoker.SupportedActionTypes.TryGetValue(typeGuid.Value, out var actionType))
                {
                    var action = instantiator.Instantiate(actionType);
                    action.Load(GetActionSaveKey_Base(saveSlot));
                    takenActions.Add(action);
                    takenSaveSlots.Add(saveSlot);
                }
            }

            // TODO Performance: Find better way instead of re-saving all new actions. Any IO is super slow
            DeleteNewActionsSaves();

            for (var i = 0; i < takenSaveSlots.Count; i += 1)
            {
                RemoveFallbackAction(takenSaveSlots[i], takenActions[i]);
            }

            TrimFreeSaveSlots();

            // 2. Take newly added actions, they were scheduled after those from previous runs
            foreach (var action in _newActions)
            {
                if (ReferenceEquals(action.FallbackInvoker, invoker))
                {
                    takenActions.Add(action);
                }
            }

            _newActions.RemoveAll(action => ReferenceEquals(action.FallbackInvoker, invoker));
            SaveNewActions();

            return takenActions;
        }

        private int GetNewActionSaveSlot(int index)
        {
            return _fallbackActionGuids.Count + index;
        }

        private void RemoveFallbackAction(int saveSlot, [NotNull] IReliableAction action)
        {
            _fallbackActionGuids[saveSlot] = null;
            _playerPrefs.DeleteKey(GetActionSaveKey_Guid(saveSlot));

            // The action is already loaded, so failing to clean up after it must not stop it or the others from being invoked
            try
            {
                action.DeleteSave(GetActionSaveKey_Base(saveSlot));
            }
            catch (Exception exception) // hide and just log exception
            {
                UnityEngine.Debug.LogException(exception);
            }
        }

        /// <summary> Moves the save slots of new actions, so call it only while they are not saved </summary>
        private void TrimFreeSaveSlots()
        {
            while (_fallbackActionGuids.Count > 0 && !_fallbackActionGuids[^1].HasValue)
            {
                _fallbackActionGuids.RemoveAt(_fallbackActionGuids.Count - 1);
            }
        }

        private void DeleteNewActionsSaves()
        {
            for (var i = 0; i < _newActions.Count; i += 1)
            {
                var saveSlot = GetNewActionSaveSlot(i);
                _playerPrefs.DeleteKey(GetActionSaveKey_Guid(saveSlot));
                _newActions[i].DeleteSave(GetActionSaveKey_Base(saveSlot));
            }
        }

        private void SaveNewActions()
        {
            SaveSlotsCount();

            for (var i = 0; i < _newActions.Count; i += 1)
            {
                SaveAction(GetNewActionSaveSlot(i), _newActions[i]);
            }

            _playerPrefs.Save();
        }

        private void SaveSlotsCount()
        {
            _playerPrefs.SetInt(CountSaveKey, _fallbackActionGuids.Count + _newActions.Count);
        }

        private void SaveAction(int saveSlot, [NotNull] IReliableAction action)
        {
            var typeGuidSaveKey = GetActionSaveKey_Guid(saveSlot);
            _playerPrefs.SetString(typeGuidSaveKey, action.TypeGuid.ToString(PlayerPrefsExt.GuidFormat));

            var baseSaveKey = GetActionSaveKey_Base(saveSlot);
            action.Save(baseSaveKey);
        }

        private void LoadAllActionGuids(out List<Guid?> list)
        {
            var slotsCount = _playerPrefs.GetInt(CountSaveKey, defaultValue: 0);
            list = new List<Guid?>(slotsCount);

            for (var saveSlot = 0; saveSlot < slotsCount; saveSlot += 1)
            {
                list.Add(LoadActionGuid(saveSlot));
            }
        }

        /// <returns> Null when the slot is free </returns>
        private Guid? LoadActionGuid(int saveSlot)
        {
            var guidSaveKey = GetActionSaveKey_Guid(saveSlot);

            if (!_playerPrefs.HasKey(guidSaveKey))
            {
                return null;
            }

            if (Guid.TryParseExact(_playerPrefs.GetString(guidSaveKey), PlayerPrefsExt.GuidFormat, out var typeGuid))
            {
                return typeGuid;
            }

            // TODO: Missing Code coverage
            throw new Exception($"Could not load action by type-guid:{guidSaveKey} at {nameof(saveSlot)}:{saveSlot}");
        }

        private string GetActionSaveKey_Base(int saveSlot)
        {
            _slottedBaseSaveKeys.EnsureSize(saveSlot + 1);

            var saveKey = _slottedBaseSaveKeys[saveSlot];

            if (string.IsNullOrEmpty(saveKey))
            {
                _stringBuilder.Clear();
                _stringBuilder.Append(BaseSaveKey);
                _stringBuilder.Append("_Action_");
                _stringBuilder.Append(saveSlot);
                saveKey = _stringBuilder.ToString(); // $"{BaseSaveKey}_Action_{saveKey}";
                _slottedBaseSaveKeys[saveSlot] = saveKey;
            }

            return saveKey;
        }

        private string GetActionSaveKey_Guid(int saveSlot)
        {
            _slottedGuidSaveKeys.EnsureSize(saveSlot + 1);

            var saveKey = _slottedGuidSaveKeys[saveSlot];

            if (string.IsNullOrEmpty(saveKey))
            {
                var baseSaveKey = GetActionSaveKey_Base(saveSlot);

                _stringBuilder.Clear();
                _stringBuilder.Append(baseSaveKey);
                _stringBuilder.Append("_TypeGuid");
                saveKey = _stringBuilder.ToString(); // $"{GetActionSaveKey_Base(saveSlot)}_TypeGuid";
                _slottedGuidSaveKeys[saveSlot] = saveKey;
            }

            return saveKey;
        }
    }
}
