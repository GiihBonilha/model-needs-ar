using System;
using System.Collections.Generic;
using System.Linq;

namespace RE4AI.DataNeeds
{
    [Serializable]
    public class DrawnQuestion
    {
        public string question_id;
        public string data_need;
        public List<string> option_order = new List<string>();
    }

    /// <summary>
    /// Sorteio do quiz (seção 5.1 do roteiro): 7 questões ativas sem repetir, no máximo 2 por Data Need,
    /// ordem das questões e das alternativas embaralhadas. Mesma seed = mesmo resultado (para retomar).
    /// </summary>
    public static class QuizDraw
    {
        public static List<QuizQuestion> EligibleQuestions(QuestionBank bank, DataNeedsConfig cfg) =>
            bank.questions
                .Where(q => q.active && (string.IsNullOrEmpty(cfg.bankVersion) || q.version == cfg.bankVersion))
                .ToList();

        /// <summary>Devolve null se não houver questões elegíveis suficientes (o quiz não começa).</summary>
        public static List<DrawnQuestion> Draw(QuestionBank bank, DataNeedsConfig cfg, int seed)
        {
            var rng = new Random(seed);
            var pool = EligibleQuestions(bank, cfg);
            if (cfg.randomizeQuestions) Shuffle(pool, rng);

            var picked = new List<QuizQuestion>();
            var perNeed = new Dictionary<string, int>();
            foreach (var q in pool)
            {
                if (picked.Count >= cfg.questionsPerSession) break;
                string need = q.data_need ?? "";
                perNeed.TryGetValue(need, out int n);
                if (cfg.maxQuestionsPerDataNeed > 0 && n >= cfg.maxQuestionsPerDataNeed) continue;
                perNeed[need] = n + 1;
                picked.Add(q);
            }
            if (picked.Count < cfg.questionsPerSession) return null;

            var result = new List<DrawnQuestion>();
            foreach (var q in picked)
            {
                var order = q.options.Select(o => o.option_id).ToList();
                if (cfg.randomizeOptions) Shuffle(order, rng);
                result.Add(new DrawnQuestion { question_id = q.question_id, data_need = q.data_need, option_order = order });
            }
            return result;
        }

        public static void Shuffle<T>(IList<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
