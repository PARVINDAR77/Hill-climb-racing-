using UnityEngine;

namespace HillRacing.Core.Startup
{
    public interface IAsyncSceneOperation
    {
        float Progress { get; }
        bool IsDone { get; }
        bool AllowSceneActivation { get; set; }
    }

    public sealed class UnityAsyncSceneOperation : IAsyncSceneOperation
    {
        private readonly AsyncOperation operation;

        public UnityAsyncSceneOperation(AsyncOperation asyncOperation)
        {
            operation = asyncOperation;
        }

        public float Progress => operation != null ? operation.progress : 0f;
        public bool IsDone => operation == null || operation.isDone;

        public bool AllowSceneActivation
        {
            get => operation != null && operation.allowSceneActivation;
            set
            {
                if (operation != null)
                {
                    operation.allowSceneActivation = value;
                }
            }
        }
    }
}
