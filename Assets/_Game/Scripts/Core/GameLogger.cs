using UnityEngine;

namespace HillRacing.Core
{
    public static class GameLogger
    {
        private const string LogPrefix = "[HillRacing] ";
        private static bool developmentLoggingEnabled = true;

        public static bool IsDevelopmentLoggingEnabled => developmentLoggingEnabled;

        public static void Configure(bool enableDevelopmentLogging)
        {
            developmentLoggingEnabled = enableDevelopmentLogging;
        }

        public static void Info(string message)
        {
            if (!developmentLoggingEnabled || string.IsNullOrEmpty(message))
            {
                return;
            }

            Debug.Log(LogPrefix + message);
        }

        public static void Warning(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }

            Debug.LogWarning(LogPrefix + message);
        }

        public static void Error(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }

            Debug.LogError(LogPrefix + message);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            developmentLoggingEnabled = true;
        }
    }
}
