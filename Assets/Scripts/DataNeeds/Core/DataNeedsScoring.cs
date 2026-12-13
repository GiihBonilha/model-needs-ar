using System;
using System.Linq;

namespace RE4AI.DataNeeds
{
    /// <summary>
    /// Fórmulas do roteiro. Classe pura (sem MonoBehaviour) para testar sem celular.
    ///   Conversa = (bruto - 70) / 280 × 400   (bruto entre 70 e 350)
    ///   Quiz     = (bruto - 245) / 315 × 600  (bruto entre 245 e 560)
    /// Os mínimos e máximos saem do conteúdo/config, então continuam certos se o número de momentos mudar.
    /// O valor decimal é guardado; o arredondamento é só na tela (Display).
    /// </summary>
    public static class DataNeedsScoring
    {
        public static int ConversationRawMin(ModuleDefinition m) => m.moments.Sum(x => x.options.Min(o => o.points));
        public static int ConversationRawMax(ModuleDefinition m) => m.moments.Sum(x => x.options.Max(o => o.points));

        public static double Normalize(double raw, double min, double max, double weight)
        {
            if (max <= min) return 0;
            double v = (raw - min) / (max - min) * weight;
            return Math.Max(0, Math.Min(weight, v));
        }

        public static double Conversation(int raw, ModuleDefinition m, DataNeedsConfig c) =>
            Normalize(raw, ConversationRawMin(m), ConversationRawMax(m), c.conversationWeight);

        public static int QuizRawMin(DataNeedsConfig c) => c.questionsPerSession * c.attemptPoints[c.maxErrors];
        public static int QuizRawMax(DataNeedsConfig c) => c.questionsPerSession * c.attemptPoints[0];

        public static double Quiz(int raw, DataNeedsConfig c) =>
            Normalize(raw, QuizRawMin(c), QuizRawMax(c), c.quizWeight);

        /// <summary>Pontos de uma questão. attempt começa em 1. Errou todas = último valor (35).</summary>
        public static int QuizPoints(DataNeedsConfig c, int attempt, bool correct)
        {
            if (correct) return c.attemptPoints[Math.Max(0, Math.Min(attempt - 1, c.attemptPoints.Count - 1))];
            return attempt >= c.maxErrors ? c.attemptPoints[c.maxErrors] : 0;
        }

        /// <summary>Pontos possíveis na tentativa atual (para o "Até N pontos").</summary>
        public static int PointsAvailable(DataNeedsConfig c, int errorsSoFar) =>
            c.attemptPoints[Math.Max(0, Math.Min(errorsSoFar, c.attemptPoints.Count - 1))];

        public static int Display(double value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);

        public static string QualityLabel(string quality)
        {
            switch (quality)
            {
                case "complete": return "Completa";
                case "partial": return "Parcialmente completa";
                case "weak": return "Fraca";
                default: return quality;
            }
        }
    }
}
