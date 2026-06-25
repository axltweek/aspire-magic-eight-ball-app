namespace MagicEightBallCore.Domains
{
    public class MagicEightBallPrediction
    {
        public enum PredictionType
        {
            Affirmative,
            Neutral,
            Negative,
        }

        public PredictionType Kind { get; private set; }
        public string Text { get; private set; }

        private static readonly IReadOnlyCollection<(PredictionType Kind, string Text)> _predictions = new List<(PredictionType Kind, string Text)>
        {
            new(PredictionType.Affirmative, "It is certain"),
            new(PredictionType.Affirmative, "It is decidedly so"),
            new(PredictionType.Affirmative, "Without a doubt"),
            new(PredictionType.Affirmative, "Yes definitely"),
            new(PredictionType.Affirmative, "You may rely on it"),
            new(PredictionType.Affirmative, "As I see it, yes"),
            new(PredictionType.Affirmative, "Most likely"),
            new(PredictionType.Affirmative, "Outlook good"),
            new(PredictionType.Affirmative, "Yes"),
            new(PredictionType.Affirmative, "Signs point to yes"),
            new(PredictionType.Neutral, "Reply hazy, try again"),
            new(PredictionType.Neutral, "Ask again later"),
            new(PredictionType.Neutral, "Better not tell you now"),
            new(PredictionType.Neutral, "Cannot predict now"),
            new(PredictionType.Neutral, "Concentrate and ask again"),
            new(PredictionType.Negative, "Don't count on it"),
            new(PredictionType.Negative, "My reply is no"),
            new(PredictionType.Negative, "My sources say no"),
            new(PredictionType.Negative, "Outlook not so good"),
            new(PredictionType.Negative, "Very doubtful"),
        };

        public static MagicEightBallPrediction AskForPrediction()
        {
            var rnd = new Random(DateTime.Now.Microsecond);
            var prediction = _predictions.ElementAt(rnd.Next(0, _predictions.Count - 1));
            return new MagicEightBallPrediction
            {
                Kind = prediction.Kind,
                Text = prediction.Text,
            };
        }
    }
}
