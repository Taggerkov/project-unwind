using UnityEngine;

namespace Kerygma
{
    /// <summary>
    /// Owns one <see cref="KerygmaHost"/> for a scene. Other components declare their channels on
    /// <see cref="Host"/> in <c>Awake</c>; the host starts in <c>Start</c> and is flushed once per
    /// frame, after every <c>Update</c>. A game with its own tick loop can use
    /// <see cref="KerygmaHost"/> directly instead.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    [AddComponentMenu("Kerygma/Kerygma Host")]
    public sealed class KerygmaHostBehaviour : MonoBehaviour
    {
        [Tooltip("Application id: lowercase letters, digits, dots and hyphens, for example org.example.game.")]
        [SerializeField] private string hostId = "org.example.game";

        [Tooltip("The name consumers show for this game.")]
        [SerializeField] private string title = "Example Game";

        [Tooltip("How many times per second Host.Due returns true.")]
        [SerializeField, Range(1, 240)] private int rate = 30;

        [Tooltip("Keep the host across scene loads.")]
        [SerializeField] private bool persistent;

        /// <summary>The host. Declare on it before <c>Start</c> runs.</summary>
        public KerygmaHost Host { get; } = new KerygmaHost();

        private void Awake()
        {
            Host.Configure(hostId, title);
            Host.Rate = rate;
            if (persistent) DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            if (!Host.Start()) Debug.LogWarning("Kerygma: " + Host.Error, this);
        }

        private void LateUpdate() => Host.Flush();

        private void OnDestroy() => Host.Dispose();
    }
}
