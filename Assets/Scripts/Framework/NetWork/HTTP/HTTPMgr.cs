using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Networking;

public class HTTPMgr : BaseMgr<HTTPMgr>
{
    private HTTPMgr(){}
    
    public BackendAPI ForBackend(string baseurl)
    {
        BackendAPI backendAPI = new BackendAPI(baseurl);
        return backendAPI;
    }
    
    public class BackendAPI
    {
        private readonly string _baseUrl;
        public BackendAPI(string baseurl)
        {
            _baseUrl = baseurl;
        }
        
        public void Get<T>(string path,UnityAction<T> success, UnityAction<string> fail=null)
        {
            MonoMgr.Instance.StartCoroutine(ReallySend<T>(UnityWebRequest.kHttpVerbGET,path,success,fail));
        }
        
        public void Delete<T>(string path,UnityAction<T> success=null,UnityAction<string> fail=null)
        {
            MonoMgr.Instance.StartCoroutine(ReallySend<T>(UnityWebRequest.kHttpVerbDELETE,path,success,fail));
        }
        
        public void Post<T>(string path,object body,UnityAction<T> success=null, UnityAction<string> fail=null)
        {
            MonoMgr.Instance.StartCoroutine(ReallySend<T>(UnityWebRequest.kHttpVerbPOST,path,success,fail,body));
        }
        
        public void Put<T>(string path,object body,UnityAction<T> success=null, UnityAction<string> fail=null)
        {
            MonoMgr.Instance.StartCoroutine(ReallySend<T>(UnityWebRequest.kHttpVerbPUT,path,success,fail,body));
        }
        
        IEnumerator ReallySend<T>(string method,string path,UnityAction<T> success=null,UnityAction<string> fail=null,object body=null)
        {
            using(var request = new UnityWebRequest(_baseUrl + path, method))
            {
                request.downloadHandler = new DownloadHandlerBuffer();
                request.timeout = 10;
                
                if (body != null)
                {
                    string json = JsonUtility.ToJson(body);
                    byte[] bytes = Encoding.UTF8.GetBytes(json);
                    request.uploadHandler = new UploadHandlerRaw(bytes);
                    request.SetRequestHeader("Content-Type", "application/json");
                }
                
                string accessToken = AuthSession.AccessToken;

                if (!string.IsNullOrWhiteSpace(accessToken))
                {
                    request.SetRequestHeader("Authorization", $"Bearer {accessToken}");
                }
                
                yield return request.SendWebRequest();
                
                if (request.result != UnityWebRequest.Result.Success)
                {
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
                    response = JsonUtility.FromJson<ApiResponse<T>>(text);
                }
                catch(System.ArgumentException)
                {
                    response = null;
                }
                
                if (response == null || string.IsNullOrEmpty(response.code))
                {
                    fail?.Invoke("响应格式不正确，缺少 code");
                    UIMgr.Instance.ShowPanel<TipPopup>(E_UILayer.System, (obj) =>
                    {
                        obj.SetMessage("响应格式不正确或缺少code");
                    });
                    yield break;
                }
                
                if (response.code != "00000")
                {
                    fail?.Invoke(response.msg);
                    
                    UIMgr.Instance.ShowPanel<TipPopup>(E_UILayer.System, (obj) =>
                    {
                        obj.SetMessage(response.msg);
                    });
                    yield break;
                }
                
                success?.Invoke(response.data);
            }
        }
    }
}
