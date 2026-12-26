namespace DocShare.WebApi.ApiHelpers;

/// <summary>The one shape every endpoint answers with, for results and errors alike.</summary>
public class ApiResponseObject
{
    public ApiResponseObject(bool success = true)
    {
        Success = success;
    }

    public ApiResponseObject(object? data, bool success = true) : this(success)
    {
        Data = data;
    }

    public ApiResponseObject(List<ErrorObject> errors) : this(errors.Count == 0)
    {
        Errors = errors;
        if (errors.Count == 1)
            Data = errors[0];
    }

    public ApiResponseObject(ErrorObject error) : this([error])
    {
    }

    public object? Data { get; set; }
    public bool Success { get; set; }
    public string ResponseClass { get; set; } = "ApiResponse";
    public List<ErrorObject> Errors { get; set; } = [];
}

public class ErrorObject
{
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool ShowToast { get; set; } = true;
    public string Type { get; set; } = string.Empty;

    /// <summary>The field the error belongs to, when there is one.</summary>
    public object? Key { get; set; }

    public ErrorObject() { }

    public ErrorObject(string message, string title = "Action Failed", string type = "Exception", bool showToast = true, object? key = null)
    {
        Title = title;
        Message = message;
        ShowToast = showToast;
        Type = type;
        Key = key;
    }
}
