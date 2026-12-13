using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RE4AI.DataNeeds
{
    /// <summary>
    /// Lê os três JSON de Assets/Resources/DataNeeds/ (config, módulo e banco de questões)
    /// e confere se o conteúdo está coerente. Os erros aparecem no Console com o prefixo [DataNeeds].
    /// </summary>
    public static class DataNeedsContentLoader
    {
        public const string Folder = "DataNeeds/";
        public const string ConfigFile = "data_needs_config";

        static DataNeedsConfig config;
        static ModuleDefinition module;
        static QuestionBank bank;

        public static DataNeedsConfig Config { get { EnsureLoaded(); return config; } }
        public static ModuleDefinition Module { get { EnsureLoaded(); return module; } }
        public static QuestionBank Bank { get { EnsureLoaded(); return bank; } }

        public static void EnsureLoaded()
        {
            if (config != null && module != null && bank != null) return;
            config = LoadJson<DataNeedsConfig>(ConfigFile) ?? new DataNeedsConfig();
            module = LoadJson<ModuleDefinition>(config.moduleFile);
            bank = LoadJson<QuestionBank>(config.questionBankFile);
            foreach (var e in Validate(config, module, bank))
                Debug.LogError("[DataNeeds] Conteúdo: " + e);
        }

        /// <summary>Força ler os arquivos de novo (útil no Editor depois de editar o JSON).</summary>
        public static void Reload()
        {
            config = null; module = null; bank = null;
            EnsureLoaded();
        }

        static T LoadJson<T>(string file) where T : class
        {
            var asset = Resources.Load<TextAsset>(Folder + file);
            if (asset == null)
            {
                Debug.LogError($"[DataNeeds] Arquivo não encontrado: Assets/Resources/{Folder}{file}.json");
                return null;
            }
            try { return JsonUtility.FromJson<T>(asset.text); }
            catch (System.Exception e)
            {
                Debug.LogError($"[DataNeeds] JSON inválido em {file}.json: {e.Message}");
                return null;
            }
        }

        public static List<string> Validate(DataNeedsConfig cfg, ModuleDefinition mod, QuestionBank qb)
        {
            var errors = new List<string>();
            if (cfg == null) { errors.Add("config ausente"); return errors; }
            if (mod == null) errors.Add("módulo ausente ou inválido");
            if (qb == null) errors.Add("banco de questões ausente ou inválido");
            if (mod != null)
            {
                if (mod.moments == null || mod.moments.Count == 0) errors.Add("nenhum momento");
                var momentIds = new HashSet<string>();
                var optionIds = new HashSet<string>();
                foreach (var m in mod.moments ?? new List<Moment>())
                {
                    if (string.IsNullOrEmpty(m.momentId)) errors.Add("momento sem momentId");
                    else if (!momentIds.Add(m.momentId)) errors.Add("momentId repetido: " + m.momentId);
                    if (m.options == null || m.options.Count != 3) errors.Add($"{m.momentId}: precisa ter 3 opções");
                    foreach (var o in m.options ?? new List<ElicitationOption>())
                    {
                        if (string.IsNullOrEmpty(o.optionId)) errors.Add($"{m.momentId}: opção sem optionId");
                        else if (!optionIds.Add(o.optionId)) errors.Add("optionId repetido: " + o.optionId);
                        if (o.quality != "complete" && o.quality != "partial" && o.quality != "weak")
                            errors.Add($"{o.optionId}: quality deve ser complete, partial ou weak");
                        if (string.IsNullOrEmpty(o.question)) errors.Add($"{o.optionId}: sem pergunta");
                        if (o.responseLines == null || o.responseLines.Count == 0) errors.Add($"{o.optionId}: sem resposta");
                        if (string.IsNullOrEmpty(o.feedback)) errors.Add($"{o.optionId}: sem feedback");
                    }
                    if (m.contextLines == null || m.contextLines.Count == 0) errors.Add($"{m.momentId}: sem falas de contexto");
                }
            }
            if (qb != null)
            {
                var ids = new HashSet<string>();
                foreach (var q in qb.questions ?? new List<QuizQuestion>())
                {
                    if (string.IsNullOrEmpty(q.question_id)) { errors.Add("questão sem question_id"); continue; }
                    if (!ids.Add(q.question_id)) errors.Add("question_id repetido: " + q.question_id);
                    if (q.options == null || q.options.Count != cfg.optionsPerQuestion)
                        errors.Add($"{q.question_id}: precisa ter {cfg.optionsPerQuestion} alternativas");
                    else
                    {
                        if (q.options.Select(o => o.option_id).Distinct().Count() != q.options.Count)
                            errors.Add($"{q.question_id}: option_id repetido");
                        if (q.FindOption(q.correct_option_id) == null)
                            errors.Add($"{q.question_id}: correct_option_id não existe entre as alternativas");
                    }
                    if (string.IsNullOrEmpty(q.hint) || string.IsNullOrEmpty(q.guided_question)
                        || string.IsNullOrEmpty(q.explanation) || string.IsNullOrEmpty(q.confirmation))
                        errors.Add($"{q.question_id}: falta hint, guided_question, explanation ou confirmation");
                }
                int eligible = QuizDraw.EligibleQuestions(qb, cfg).Count;
                if (eligible < cfg.questionsPerSession)
                    errors.Add($"banco tem só {eligible} questões ativas da versão {cfg.bankVersion}; o quiz precisa de {cfg.questionsPerSession}");
            }
            if (cfg.attemptPoints == null || cfg.attemptPoints.Count < cfg.maxErrors + 1)
                errors.Add("attemptPoints precisa de maxErrors + 1 valores");
            return errors;
        }
    }
}
