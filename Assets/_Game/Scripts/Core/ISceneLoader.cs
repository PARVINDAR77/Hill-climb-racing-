using UnityEngine;

namespace HillRacing.Core
{
    public interface ISceneLoader
    {
        string ActiveSceneName { get; }
        bool CanLoadScene(string sceneName);
        bool LoadScene(string sceneName);
        AsyncOperation LoadSceneAsync(string sceneName);
    }
}
