using FastEndpoints;
using MagicEightBallCore.Domains;

namespace MagicEightBallApp.ApiService.Infrastructure.Endpoints
{
    public class AskMagicEightBallEndpoint : Ep.NoReq.Res<AskMagicEightBallEndpointResponse>
    {
        public override void Configure()
        {
            Get("/ask-magic-8-ball");
            AllowAnonymous();
        }

        public async override Task HandleAsync(CancellationToken ct)
        {
            var prediction = MagicEightBallPrediction.AskForPrediction();

            // Structured log: the named placeholders become fields/attributes,
            // exported via OTLP -> collector -> Loki (queryable in Grafana).
            Logger.LogInformation(
                "Magic 8 ball answered {PredictionKind}: {PredictionText}",
                prediction.Kind, prediction.Text);

            await Send.OkAsync(new AskMagicEightBallEndpointResponse
            {
                PredictionKind = prediction.Kind.ToString(),
                PredictionText = prediction.Text,
            });
        }
    }

    public class AskMagicEightBallEndpointResponse
    {
        public string PredictionKind { get; set; }
        public string PredictionText { get; set; }
    }
}
