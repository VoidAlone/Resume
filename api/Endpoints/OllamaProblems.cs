using Resume.Services;

namespace Resume.Endpoints;

internal static class OllamaProblems
{
    public static IResult ForSuggestion(OllamaException error, string title)
    {
        var (status, detail) = error.Failure switch
        {
            OllamaFailure.NotConfigured => (503, "Set Ollama__Model and use a loopback Ollama address, then restart the API."),
            OllamaFailure.Unavailable => (503, "Could not connect to Ollama. Start Ollama and try again."),
            OllamaFailure.ModelNotFound => (503, "Ollama couldn't find the configured model. Check the exact tag with ollama list."),
            OllamaFailure.Timeout => (504, "Ollama took too long to respond. Try again once the model has loaded."),
            OllamaFailure.RejectedRequest => (502, "Ollama couldn't run this request. Check the model, its thinking setting, and the Ollama logs."),
            _ => (502, "Ollama didn't return usable suggestions or questions. Try again or add more detail to the source.")
        };
        return Results.Problem(title: title, detail: detail, statusCode: status);
    }
}
