using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// 音频管理器。
/// 负责背景音乐和音效的播放、音量管理，以及音频资源的释放。
/// 音效播放对象通过对象池复用。
/// </summary>
public class MusicMgr : BaseMgr<MusicMgr>
{
    private MusicMgr()
    {
        // 读取保存的音量设置，并将数值限制在 0～1
        _bkMusicValue = Mathf.Clamp01(
            PlayerPrefs.GetFloat("MusicVolume", 0.1f));

        _soundValue = Mathf.Clamp01(
            PlayerPrefs.GetFloat("SoundVolume", 0.1f));

        // 在固定更新阶段检查并回收播放结束的音效
        MonoMgr.Instance.AddFixedUpdateEvent(RecycleFinishedSounds);
    }
    
    // 背景音乐播放器、音量和当前加载的音频资源
    private AudioSource _bkMusic;
    private float _bkMusicValue = 0.1f;
    private AudioClip _loadedClip;
    
    // 音效音量
    private float _soundValue = 0.1f;
    
    // 记录正在播放的 AudioSource 及其加载的 AudioClip
    private readonly Dictionary<AudioSource,AudioClip> _playingSounds = new Dictionary<AudioSource,AudioClip>();
    // 暂存播放结束的 AudioSource，避免遍历字典时直接修改字典
    private readonly List<AudioSource> _finishedSounds = new List<AudioSource>();
    
    public float BKMusicValue => _bkMusicValue;
    public float SoundValue => _soundValue;
    
    /// <summary>
    /// 异步加载并播放指定背景音乐。
    /// </summary>
    public void PlayBKMusic(string name)
    {
        ABMgr.Instance.LoadAsync<AudioClip>("Music/" + name, (clip) =>
        {
            // 新资源加载完成后，停止旧音乐并释放旧资源
            StopBKMusic();
            _loadedClip = clip;
            
            // 首次播放时创建跨场景保留的背景音乐播放器
            if (_bkMusic == null)
            {
                var obj = new GameObject("BKMusic");
                Object.DontDestroyOnLoad(obj);
                _bkMusic = obj.AddComponent<AudioSource>();
            }
            _bkMusic.clip = clip;
            _bkMusic.loop = true;
            _bkMusic.volume = _bkMusicValue;
            _bkMusic.Play();
        });
    }
    
    /// <summary>
    /// 停止背景音乐，并释放当前加载的 AudioClip。
    /// </summary>
    public void StopBKMusic()
    {
        if (_bkMusic != null)
        {
            _bkMusic.Stop();
            _bkMusic.clip = null;
        }
        
        if (_loadedClip != null)
        {
            AudioClip oldClip = _loadedClip;
            _loadedClip = null;
            ABMgr.Instance.Release(oldClip);
        }
    }
    
    /// <summary>
    /// 暂停背景音乐。
    /// </summary>
    public void PauseBKMusic()
    {
        if (_bkMusic != null)
            _bkMusic.Pause();
    }
    
    /// <summary>
    /// 恢复暂停的背景音乐。
    /// </summary>
    public void ResumeBKMusic()
    {
        if (_bkMusic != null)
            _bkMusic.UnPause();
    }
    
    /// <summary>
    /// 修改并保存背景音乐音量。
    /// </summary>
    public void ChangeBKMusicValue(float value)
    {
        _bkMusicValue = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat("MusicVolume", _bkMusicValue);
        
        // 播放器已创建时，同步更新当前音量
        if (_bkMusic != null)
            _bkMusic.volume = _bkMusicValue;
    }
    
    /// <summary>
    /// 异步加载并播放一次指定音效。
    /// </summary>
    public void PlaySound(string name)
    {
        ABMgr.Instance.LoadAsync<AudioClip>("Sound/" + name, clip =>
        {
            // 从对象池获取音效播放对象
            GameObject obj = PoolMgr.Instance.GetObj("Sound/soundObj");
            AudioSource source = obj.GetComponent<AudioSource>();
            
            // 清理播放器可能保留的上一次播放状态
            source.Stop();
            source.clip = null;
            
            // 如果该播放器仍关联旧资源，先释放旧资源
            if (_playingSounds.TryGetValue(source, out AudioClip oldClip))
                ABMgr.Instance.Release(oldClip);
            
            // 保存播放器与本次加载资源的对应关系，供结束后释放
            _playingSounds[source] = clip;
            
            source.clip = clip;
            source.loop = false;
            source.volume = _soundValue;
            source.Play();
        });
    }
    
    /// <summary>
    /// 检查已结束的音效，释放音频资源并回收播放对象。
    /// </summary>
    private void RecycleFinishedSounds()
    {
        _finishedSounds.Clear();
        
        // 第一轮先记录已结束的音效
        foreach (var sound in _playingSounds)
        {
            AudioSource source = sound.Key;
            if (source == null || !source.isPlaying)
                _finishedSounds.Add(source);
        }
        
        // 第二轮再移除记录，避免遍历字典时修改字典
        foreach (AudioSource source in _finishedSounds)
        {
            AudioClip clip = _playingSounds[source];
            _playingSounds.Remove(source);
            
            if (source != null)
                source.clip = null;
            
            // 释放音效资源，并将播放对象放回对象池
            ABMgr.Instance.Release(clip);
            
            if (source != null)
                PoolMgr.Instance.PushObj(source.gameObject);
        }
    }
    
    /// <summary>
    /// 修改并保存音效音量，同时更新正在播放的音效。
    /// </summary>
    public void ChangeSoundValue(float value)
    {
        _soundValue = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat("SoundVolume", _soundValue);

        foreach (var sound in _playingSounds)
        {
            AudioSource source = sound.Key;

            if (source != null)
                source.volume = _soundValue;
        }
    }
}
