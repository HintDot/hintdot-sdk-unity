using UnityEngine;

namespace HintDotSdk
{
    /*
     * Sees the first frame after the first scene is loaded, whether the game has called Init by then or not. The
     * object lives for that one frame. Its Update runs after every Awake and Start of the scene, so their work is in
     * the time. Not in the Editor, where the start says nothing about players' machines.
     */
    [AddComponentMenu("")]
    [DisallowMultipleComponent]
    internal sealed class FirstFrameWatch : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Watch()
        {
            if (Application.isEditor)
            {
                return;
            }

            var host = new GameObject("[HintDot first frame]") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(host);
            host.AddComponent<FirstFrameWatch>();
        }

        private void Update()
        {
            HintDot.OnFirstFrame();
            Destroy(gameObject);
        }
    }
}
