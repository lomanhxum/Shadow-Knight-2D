using UnityEngine;

namespace ActionAdventure2D.Core
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Audio Sources")]
        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Clips")]
        [SerializeField] private AudioClip bgmMain;
        [SerializeField] private AudioClip sfxAttack;
        [SerializeField] private AudioClip sfxJump;
        [SerializeField] private AudioClip sfxHurt;
        [SerializeField] private AudioClip sfxEnemyDie;
        [SerializeField] private AudioClip sfxPowerUp;
        [SerializeField] private AudioClip sfxClick;
        [SerializeField] private AudioClip sfxBuy;

        [Header("Volumes")]
        [SerializeField, Range(0f, 1f)] private float bgmVolume = 0.30f;
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.72f;

        private bool _isMuted;
        public bool IsMuted => _isMuted;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            EnsureAudioSources();
        }

        private void Start()
        {
            PlayBgm(bgmMain);
        }

        private void EnsureAudioSources()
        {
            if (bgmSource == null)
            {
                bgmSource = gameObject.AddComponent<AudioSource>();
                bgmSource.loop = true;
                bgmSource.playOnAwake = false;
                bgmSource.volume = bgmVolume;
            }

            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.loop = false;
                sfxSource.playOnAwake = false;
                sfxSource.volume = sfxVolume;
            }
        }

        public void PlayBgm(AudioClip clip)
        {
            if (clip == null || bgmSource == null) return;
            if (bgmSource.clip == clip && bgmSource.isPlaying) return;

            bgmSource.clip = clip;
            bgmSource.volume = _isMuted ? 0f : bgmVolume;
            bgmSource.Play();
        }

        public void ToggleMute()
        {
            _isMuted = !_isMuted;
            if (bgmSource != null) bgmSource.volume = _isMuted ? 0f : bgmVolume;
        }

        public void PlayAttack() => PlaySfx(sfxAttack, 0.95f, 1.12f, 0.75f);
        public void PlaySkill() => PlaySfx(sfxAttack, 0.75f, 0.85f, 0.9f);
        public void PlayJump() => PlaySfx(sfxJump, 0.95f, 1.08f, 0.7f);
        public void PlayDash() => PlaySfx(sfxJump, 1.25f, 1.40f, 0.65f);
        public void PlaySlam() => PlaySfx(sfxEnemyDie, 0.70f, 0.82f, 0.85f);
        public void PlayHurt() => PlaySfx(sfxHurt, 0.92f, 1.08f, 0.8f);
        public void PlayEnemyDie() => PlaySfx(sfxEnemyDie, 0.92f, 1.08f, 0.85f);
        public void PlayPowerUp() => PlaySfx(sfxPowerUp, 0.98f, 1.05f, 0.85f);
        public void PlayClick() => PlaySfx(sfxClick, 0.96f, 1.04f, 0.8f);
        public void PlayBuy() => PlaySfx(sfxBuy, 0.98f, 1.06f, 0.9f);

        private void PlaySfx(AudioClip clip, float minPitch, float maxPitch, float volumeScale)
        {
            if (_isMuted || clip == null || sfxSource == null) return;

            sfxSource.pitch = Random.Range(minPitch, maxPitch);
            sfxSource.PlayOneShot(clip, sfxVolume * volumeScale);
        }
    }
}
