using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Networking;

/// <summary>
/// HTTP 管理器。
/// 为指定的后端地址创建请求接口，统一处理请求和响应。
/// </summary>
public class HTTPMgr : BaseMgr<HTTPMgr>
{
    private HTTPMgr(){}
    
    /// <summary>
    /// 根据后端基础地址创建 HTTP 接口对象。
    /// </summary>
    public BackendAPI ForBackend(string baseurl)
    {
        BackendAPI backendAPI = new BackendAPI(baseurl);
        return backendAPI;
    }
    
    /// <summary>
    /// 封装对同一个后端服务的 HTTP 请求。
    /// </summary>
    public class BackendAPI
    {
        // 后端基础地址，请求时与接口路径拼接
        private readonly string _baseUrl;
        public BackendAPI(string baseurl)
        {
            _baseUrl = baseurl;
        }
        
        /// <summary>
        /// 发送 GET 请求。
        /// T 为响应中 data 字段对应的数据类型。
        /// </summary>
        public void Get<T>(string path,UnityAction<T> success, UnityAction<string> fail=null)
        {
            MonoMgr.Instance.StartCoroutine(ReallySend<T>(UnityWebRequest.kHttpVerbGET,path,success,fail));
        }
        
        /// <summary>
        /// 发送 DELETE 请求。
        /// </summary>
        public void Delete<T>(string path,UnityAction<T> success=null,UnityAction<string> fail=null)
        {
            MonoMgr.Instance.StartCoroutine(ReallySend<T>(UnityWebRequest.kHttpVerbDELETE,path,success,fail));
        }
        
        /// <summary>
        /// 发送 POST 请求，可通过 body 传递请求数据。
        /// </summary>
        public void Post<T>(string path,object body,UnityAction<T> success=null, UnityAction<string> fail=null)
        {
            MonoMgr.Instance.StartCoroutine(ReallySend<T>(UnityWebRequest.kHttpVerbPOST,path,success,fail,body));
        }
        
        /// <summary>
        /// 发送 PUT 请求，可通过 body 传递请求数据。
        /// </summary>
        public void Put<T>(string path,object body,UnityAction<T> success=null, UnityAction<string> fail=null)
        {
            MonoMgr.Instance.StartCoroutine(ReallySend<T>(UnityWebRequest.kHttpVerbPUT,path,success,fail,body));
        }
        
        /// <summary>
        /// 统一构建并发送请求，解析服务端响应后执行对应回调。
        /// </summary>
        IEnumerator ReallySend<T>(string method,string path,UnityAction<T> success=null,UnityAction<string> fail=null,object body=null)
        {
            // using 确保请求使用结束后释放相关资源
            using(var request = new UnityWebRequest(_baseUrl + path, method))
            {
                // 使用缓冲区接收响应，并设置超时时间
                request.downloadHandler = new DownloadHandlerBuffer();
                request.timeout = 10;
                
                if (body != null)
                {
                    // 将请求体序列化为 JSON，再编码为 UTF-8 字节
                    string json = JsonUtility.ToJson(body);
                    byte[] bytes = Encoding.UTF8.GetBytes(json);
                    request.uploadHandler = new UploadHandlerRaw(bytes);
                    request.SetRequestHeader("Content-Type", "application/json");
                }
                
                string accessToken = AuthSession.AccessToken;
                
                if (!string.IsNullOrWhiteSpace(accessToken))
                {
                    // 登录后自动为请求添加身份凭证
                    request.SetRequestHeader("Authorization", $"Bearer {accessToken}");
                }
                
                // 等待请求完成
                yield return request.SendWebRequest();
                
                if (request.result != UnityWebRequest.Result.Success)
                {
                    // 请求失败时通知调用方，并显示错误提示
                    string errorMessage = request.error;
                    fail?.Invoke(errorMessage);
                    
                    UIMgr.Instance.ShowPanel<TipPopup>(
                        E_UILayer.System, (panel) =>
                    {
                        panel.SetMessage(errorMessage);
                    });
                    yield break;
                }
                
                string text = request.downloadHandler.text;
                ApiResponse<T> response;
                
                try
                {
                    // 将统一响应格式反序列化为 ApiResponse<T>
                    response = JsonUtility.FromJson<ApiResponse<T>>(text);
                }
                catch(System.ArgumentException)
                {
                    response = null;
                }
                
                if (response == null || string.IsNullOrEmpty(response.code))
                {
                    // 响应无法解析或缺少业务状态码
                    fail?.Invoke("响应格式不正确，缺少 code");
                    UIMgr.Instance.ShowPanel<TipPopup>(E_UILayer.System, (obj) =>
                    {
                        obj.SetMessage("响应格式不正确或缺少code");
                    });
                    yield break;
                }
                
                if (response.code != "00000")
                {
                    // 服务端返回业务失败，通知调用方并显示提示
                    fail?.Invoke(response.msg);
                    
                    UIMgr.Instance.ShowPanel<TipPopup>(E_UILayer.System, (obj) =>
                    {
                        obj.SetMessage(response.msg);
                    });
                    yield break;
                }
                
                // 请求和业务处理均成功，将 data 传给调用方
                success?.Invoke(response.data);
            }
        }
    }
}
