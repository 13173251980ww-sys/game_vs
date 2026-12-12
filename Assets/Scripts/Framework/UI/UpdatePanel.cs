
using UnityEngine;
using UnityEngine.UI;

public class UpdatePanel : BasePanel
{
    public void ShowStatus(string message)
    {
        GetControl<Text>("StatusText").text = message;
        SetProgressVisible(false);
    }

    public void ShowDownload(long downloadedBytes, long totalBytes)
    {
        if (totalBytes <= 0)
        {
            ShowStatus("正在准备下载…");
            return;
        }

        long receivedBytes = System.Math.Clamp(downloadedBytes, 0L, totalBytes);
        float progress = (float)((double)receivedBytes / totalBytes);

        GetControl<Text>("StatusText").text = "正在下载资源更新…";
        GetControl<Slider>("ProgressSlider").SetValueWithoutNotify(progress);
        GetControl<Text>("SizeText").text =
            $"{FormatSize(receivedBytes)} / {FormatSize(totalBytes)}";
        GetControl<Text>("PercentText").text =
            $"{Mathf.FloorToInt(progress * 100f)}%";

        SetProgressVisible(true);
    }

    private void SetProgressVisible(bool visible)
    {
        GetControl<Slider>("ProgressSlider").gameObject.SetActive(visible);
        GetControl<Text>("SizeText").gameObject.SetActive(visible);
        GetControl<Text>("PercentText").gameObject.SetActive(visible);
    }

    private static string FormatSize(long bytes)
    {
        return bytes >= 1024 * 1024
            ? $"{bytes / (1024d * 1024):0.0} MB"
            : $"{bytes / 1024d:0.0} KB";
    }
}
