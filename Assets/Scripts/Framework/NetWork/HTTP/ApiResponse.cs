[System.Serializable]
public class ApiResponse<T> 
{
    public string code;
    public string msg;
    public T data;
}
