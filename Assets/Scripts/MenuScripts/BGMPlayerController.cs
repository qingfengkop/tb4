using System.Collections;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class BGMPlayerController : MonoBehaviour
{
    public static BGMPlayerController Instance { get; private set; }

    [Header("Audio")]
    public AudioSource audioSource;            // 可在 Inspector 指定，若为空将在 Awake 时 GetComponent
    public AudioClip defaultClip;              // 启动时默认播放的曲目（可为空）
    public bool playOnStart = true;
    public bool loop = true;
    [Range(0f, 1f)] public float defaultVolume = 1f;

    [Header("Fade")]
    public float defaultFadeDuration = 1f;    // 默认淡入/淡出时间

    void Awake()
    {
        // 确保只有一个实例跨场景存在
        var others = FindObjectsOfType<BGMPlayerController>();
        if (others.Length > 1)
        {
            // 如果已经存在其他实例，销毁当前（避免重复播放）
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = loop;
        audioSource.volume = Mathf.Clamp01(defaultVolume);
    }

    void Start()
    {
        if (playOnStart && defaultClip != null)
        {
            Play(defaultClip, true);
        }
    }

    // 直接播放一个 AudioClip（可选择是否强制重启）
    public void Play(AudioClip clip, bool forceRestart = false)
    {
        if (clip == null) return;
        if (!forceRestart && audioSource.isPlaying && audioSource.clip == clip) return;

        audioSource.clip = clip;
        audioSource.loop = loop;
        audioSource.volume = Mathf.Clamp01(defaultVolume);
        audioSource.Play();
    }

    // 从 Resources 加载并播放 （路径示例："Audio/BGM/main_theme"）
    public void Play(string resourcesPath, bool forceRestart = false)
    {
        var clip = Resources.Load<AudioClip>(resourcesPath);
        if (clip == null)
        {
            Debug.LogWarning($"[BGMPlayerController] Resources.Load<AudioClip> failed for path: {resourcesPath}");
            return;
        }
        Play(clip, forceRestart);
    }

    // 停止播放（立即）
    public void Stop()
    {
        audioSource.Stop();
    }

    // 逐渐淡到指定音量（duration 秒），返回 Coroutine 以便外部 StopCoroutine
    public Coroutine FadeTo(float targetVolume, float duration)
    {
        return StartCoroutine(FadeRoutine(Mathf.Clamp01(targetVolume), Mathf.Max(0.0001f, duration)));
    }

    // 使用淡出然后切换到新 clip 再淡入
    public Coroutine CrossFadeTo(AudioClip newClip, float fadeOutDuration = 0.5f, float fadeInDuration = 0.5f)
    {
        return StartCoroutine(CrossFadeRoutine(newClip, fadeOutDuration, fadeInDuration));
    }

    // 直接带淡入播放（从 0 到 defaultVolume）
    public Coroutine PlayWithFadeIn(AudioClip clip, float fadeInDuration)
    {
        return StartCoroutine(PlayWithFadeInRoutine(clip, fadeInDuration));
    }

    // 设置当前音量（立即）
    public void SetVolume(float volume)
    {
        audioSource.volume = Mathf.Clamp01(volume);
    }

    // 淡化协程实现
    private IEnumerator FadeRoutine(float target, float duration)
    {
        float start = audioSource.volume;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            audioSource.volume = Mathf.Lerp(start, target, t / duration);
            yield return null;
        }
        audioSource.volume = target;

        // 如果目标音量为 0，则停止播放（可选）
        if (Mathf.Approximately(target, 0f) && audioSource.isPlaying)
        {
            audioSource.Stop();
        }
    }

    private IEnumerator CrossFadeRoutine(AudioClip newClip, float fadeOutDuration, float fadeInDuration)
    {
        if (audioSource.isPlaying)
        {
            yield return FadeRoutine(0f, fadeOutDuration);
        }

        if (newClip != null)
        {
            audioSource.clip = newClip;
            audioSource.Play();
            audioSource.volume = 0f;
            yield return FadeRoutine(defaultVolume, fadeInDuration);
        }
    }

    private IEnumerator PlayWithFadeInRoutine(AudioClip clip, float fadeInDuration)
    {
        if (clip == null) yield break;
        audioSource.clip = clip;
        audioSource.Play();
        audioSource.volume = 0f;
        yield return FadeRoutine(defaultVolume, fadeInDuration);
    }

    // 可选：调试用，打印当前状态
    public void DebugPrintState()
    {
        Debug.Log($"[BGMPlayerController] Playing: {audioSource.isPlaying}, Clip: {(audioSource.clip != null ? audioSource.clip.name : "null")}, Volume: {audioSource.volume}");
    }
}