using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// 首先，音乐播放器要管理背景音乐和音效。
/// 用AB包管理资源需要保存对他的引用，因为我们需要手动管理他的内存
/// 在每次播放背景音乐前，我们需要先调用StopMusic，释放上一次AB包加载的音乐资源
///
/// 音效在播放时需要在缓存池里拿obj，然后往obj里添加音效播放组件。拿的时候需要判断一下如果有旧clip就清空
/// 音效在播放完后需要放回缓存池，写一个检测方法放到物理帧检测中，将播放完的audioSource从播放字典里移除，放入结束列表中然后清空
///
/// 一个obj挂多个audioSource的方法适合于2DUI游戏
/// 多个obj，一个obj对应一个audioSource适合引入位置的3D游戏
/// </summary>
public class MusicMgr : BaseMgr<MusicMgr>
{
    private MusicMgr()
    {
        _bkMusicValue = Mathf.Clamp01(
            PlayerPrefs.GetFloat("MusicVolume", 0.1f));

        _soundValue = Mathf.Clamp01(
            PlayerPrefs.GetFloat("SoundVolume", 0.1f));

        MonoMgr.Instance.AddFixedUpdateEvent(RecycleFinishedSounds);
    }
    
    private AudioSource _bkMusic;
    private float _bkMusicValue = 0.1f;
    private AudioClip _loadedClip;
    
    private float _soundValue = 0.1f;
    
    private readonly Dictionary<AudioSource,AudioClip> _playingSounds = new Dictionary<AudioSource,AudioClip>();
    private readonly List<AudioSource> _finishedSounds = new List<AudioSource>();
    
    public float BKMusicValue => _bkMusicValue;
    public float SoundValue => _soundValue;
    
    public void PlayBKMusic(string name)
    {
        ABMgr.Instance.LoadAsync<AudioClip>("Music/" + name, (clip) =>
        {
            StopBKMusic();
            _loadedClip = clip;
            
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
    
    public void PauseBKMusic()
    {
        if (_bkMusic != null)
            _bkMusic.Pause();
    }
    
    public void ResumeBKMusic()
    {
        if (_bkMusic != null)
            _bkMusic.UnPause();
    }
    
    public void ChangeBKMusicValue(float value)
    {
        _bkMusicValue = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat("MusicVolume", _bkMusicValue);
        
        if (_bkMusic != null)
            _bkMusic.volume = _bkMusicValue;
    }
    
    public void PlaySound(string name)
    {
        ABMgr.Instance.LoadAsync<AudioClip>("Sound/" + name, clip =>
        {
            GameObject obj = PoolMgr.Instance.GetObj("Sound/soundObj");
            AudioSource source = obj.GetComponent<AudioSource>();
            
            source.Stop();
            source.clip = null;
            
            if (_playingSounds.TryGetValue(source, out AudioClip oldClip))
                ABMgr.Instance.Release(oldClip);
            
            _playingSounds[source] = clip;
            
            source.clip = clip;
            source.loop = false;
            source.volume = _soundValue;
            source.Play();
        });
    }
    
    private void RecycleFinishedSounds()
    {
        _finishedSounds.Clear();
        
        foreach (var sound in _playingSounds)
        {
            AudioSource source = sound.Key;
            if (source == null || !source.isPlaying)
                _finishedSounds.Add(source);
        }
        
        foreach (AudioSource source in _finishedSounds)
        {
            AudioClip clip = _playingSounds[source];
            _playingSounds.Remove(source);

            if (source != null)
                source.clip = null;
            
            ABMgr.Instance.Release(clip);
            
            if (source != null)
                PoolMgr.Instance.PushObj(source.gameObject);
        }
    }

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
