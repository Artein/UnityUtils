using System;
using UnityUtils.Invocation.ReliableAction;
using UnityUtils.UnityApi;

namespace Invocation.ReliableAction.Helpers
{
    internal sealed class TestsModel_IncrementCounter_ReliableAction : BaseReliableAction<TestsModel_IncrementCounter_ReliableAction.Args>
    {
        public TestsModel_IncrementCounter_ReliableAction(TestsModel testsModel, IReliableActionsStorage storage, IFallbackInvoker invoker,
            bool isFallbackInvocation = false, int incrementValue = DefaultIncrementValue)
            : base(storage, invoker, isFallbackInvocation, new Args { PlayerPrefs = testsModel.PlayerPrefs, IncrementValue = incrementValue })
        {
            _testsModel = testsModel;
        }

        private const int DefaultIncrementValue = 1;
        public static readonly Guid StaticTypeGuid = new("C3B7E643-9358-4FCF-9337-9BA6403F1F11");
        public override Guid TypeGuid => StaticTypeGuid;
        private readonly TestsModel _testsModel;
        private IPlayerPrefsUnityApi _playerPrefs;
        public int IncrementValue { get; set; }

        public override void Save(string saveKey)
        {
            _playerPrefs.SetInt(GetIncrementValueSaveId(saveKey), IncrementValue);
        }

        public override void Load(string saveKey)
        {
            IncrementValue = _playerPrefs.GetInt(GetIncrementValueSaveId(saveKey), DefaultIncrementValue);
        }

        public override void DeleteSave(string saveKey)
        {
            _playerPrefs.DeleteKey(GetIncrementValueSaveId(saveKey));
        }

        protected override void OnConstructing(Args args)
        {
            base.OnConstructing(args);

            _playerPrefs = args.PlayerPrefs;
            IncrementValue = args.IncrementValue;
        }

        protected override void Invoke()
        {
            _testsModel.Count += IncrementValue;
        }

        private static string GetIncrementValueSaveId(string saveKey)
        {
            return $"{saveKey}_{nameof(IncrementValue)}";
        }

        public struct Args
        {
            public IPlayerPrefsUnityApi PlayerPrefs;
            public int IncrementValue;
        }
    }
}
