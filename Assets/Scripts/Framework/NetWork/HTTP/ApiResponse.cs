/// <summary>
/// 服务端统一响应格式。
/// T 表示 data 字段对应的具体业务数据类型。
/// </summary>
[System.Serializable]
public class ApiResponse<T> 
{
    // 业务状态码，项目中 "00000" 表示成功
    public string code;
    
    // 服务端返回的提示或错误信息
    public string msg;
    
    // 具体业务数据，类型由请求时指定
    public T data;
}
