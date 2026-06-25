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
