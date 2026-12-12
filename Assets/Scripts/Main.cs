using System.Collections;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

public class Main : MonoBehaviour 
{
    private const string AppearanceLabel = "character-appearance";

    [SerializeField] private UpdatePanel updatePanelPrefab;
    
    private IEnumerator Start()
    {
        var panel = Instantiate(updatePanelPrefab);
        panel.ShowMe();
        panel.ShowStatus("正在检查资源更新…");
        
        //启动Addressables初始化，并等待他完成
        var initialization = Addressables.InitializeAsync(false);
        yield return initialization;

        //检查初始化是否成功
        if (!FinishOperation(initialization, panel, "资源初始化失败"))
            yield break;
        
        // 检查远程 Catalog 是否有更新，并等待检查完成。
        var check = Addressables.CheckForCatalogUpdates(false);
        yield return check;
        
        //检查成功才读取结果，并把有更新的 Catalog ID 列表保存到 catalogs
        var catalogs = check.Status == AsyncOperationStatus.Succeeded
            ? check.Result
            : null;

        //检查是否检查成功
        if (!FinishOperation(check, panel, "检查资源更新失败"))
            yield break;

        //如果有待更新的资源，则进行更新资源目录
        if (catalogs != null && catalogs.Count > 0)
        {
            panel.ShowStatus("正在更新资源目录…");

            //开始下载并应用列表中的新版 Catalog
            var update = Addressables.UpdateCatalogs(catalogs, autoReleaseHandle: false);
            yield return update;

            //检查更新资源目录是否成功
            if (!FinishOperation(update, panel, "更新资源目录失败"))
                yield break;
        }
        
        // Catalog 没变化时也要检查，首次安装的设备可能还没有下载过这些包。
        var size = Addressables.GetDownloadSizeAsync(AppearanceLabel);
        yield return size;
        
        //获取需要下载的字节大小
        long requiredBytes = size.Status == AsyncOperationStatus.Succeeded
            ? size.Result
            : 0;
        
        //检查获取下载大小是否成功
        if (!FinishOperation(size, panel, "获取下载大小失败"))
            yield break;
        
        if (requiredBytes > 0)
        {
            panel.ShowDownload(0, requiredBytes);

            //开始下载character-appearance 标签下的资源需要用到的 AB 包
            var download = Addressables.DownloadDependenciesAsync(
                AppearanceLabel, autoReleaseHandle: false);

            //下载过程中显示下载进度
            while (!download.IsDone)
            {
                var progress = download.GetDownloadStatus();
                long totalBytes = progress.TotalBytes > 0
                    ? progress.TotalBytes
                    : requiredBytes;

                panel.ShowDownload(progress.DownloadedBytes, totalBytes);
                yield return null;
            }

            //检查是否下载成功
            if (!FinishOperation(download, panel, "下载外观资源失败"))
                yield break;
        }

        panel.HideMe(() => Destroy(panel.gameObject));
        UIMgr.Instance.ShowPanel<LoginPanel>(E_UILayer.Bottom);
    }
    
    /// <summary>
    /// 检查已完成的 Addressables 操作并释放其句柄。
    /// </summary>
    /// <param name="handle">已完成且尚未释放的 Addressables 操作句柄。</param>
    /// <param name="panel">用于显示错误提示的更新面板。</param>
    /// <param name="errorMessage">描述当前步骤失败原因的提示文字。</param>
    /// <returns>操作成功时返回 true，失败时返回 false。</returns>
    private static bool FinishOperation(
        AsyncOperationHandle handle, UpdatePanel panel, string errorMessage)
    {
        bool succeeded = handle.Status == AsyncOperationStatus.Succeeded;

        if (!succeeded)
        {
            Debug.LogError($"{errorMessage}：{handle.OperationException}");
            panel.ShowStatus($"{errorMessage}，请检查网络后重启游戏。");
        }

        Addressables.Release(handle);
        return succeeded;
    }

    public void HidePanel()
    {
        UIMgr.Instance.HidePanel<LoginPanel>(false);
    }
}