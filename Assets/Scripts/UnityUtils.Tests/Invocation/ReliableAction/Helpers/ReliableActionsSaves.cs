using UnityEngine;

namespace Invocation.ReliableAction.Helpers
{
    /// <summary>
    /// What these tests save in the real PlayerPrefs. Without cleaning, one run leaves entries that break the next run on the same computer
    /// </summary>
    internal static class ReliableActionsSaves
    {
        private const string BaseKey = "UU_ReliableActionsStorage";
        private const int MostActionsInOneTest = 10;

        public static void Delete()
        {
            PlayerPrefs.DeleteKey($"{BaseKey}_Count");
            for (var slot = 0; slot < MostActionsInOneTest; slot += 1)
            {
                PlayerPrefs.DeleteKey($"{BaseKey}_Action_{slot}_TypeGuid");
                PlayerPrefs.DeleteKey($"{BaseKey}_Action_{slot}_{nameof(TestsModel_IncrementCounter_ReliableAction.IncrementValue)}");
            }
            PlayerPrefs.Save();
        }
    }
}
