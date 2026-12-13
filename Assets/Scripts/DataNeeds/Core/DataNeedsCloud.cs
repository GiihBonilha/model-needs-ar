using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Firebase.Firestore;
using UnityEngine;

namespace RE4AI.DataNeeds
{
    /// <summary>
    /// Gravação no Firestore. Coleção nova "sessions" (um documento por sessão, com momentos, quiz e
    /// eventos dentro), sem mexer nos campos mission1* do Model Needs. O documento do jogador ganha só
    /// um resumo (dataNeeds*) e o código anônimo (participantCode).
    /// O nome do aluno nunca vai para "sessions": lá só aparece o código.
    /// </summary>
    public static class DataNeedsCloud
    {
        public const string SessionsCollection = "sessions";

        static bool saving;
        static DataNeedsSession pending;

        static async Task<bool> WaitFirebase(float timeoutSeconds = 15f)
        {
            float waited = 0f;
            while (!FirebaseManager.IsReady && waited < timeoutSeconds)
            {
                await Task.Delay(200);
                waited += 0.2f;
            }
            return FirebaseManager.IsReady;
        }

        /// <summary>Envia a sessão inteira (sobrescreve). Se já houver um envio em andamento, envia de novo no fim.</summary>
        public static async void SaveSession(DataNeedsSession s)
        {
            if (s == null) return;
            pending = s;
            if (saving) return;
            saving = true;
            try
            {
                if (!await WaitFirebase()) return; // sem Firebase (ex.: cena aberta direto no Editor): fica só o arquivo local
                while (pending != null)
                {
                    var toSave = pending;
                    pending = null;
                    var data = ToMap(toSave);
                    await FirebaseManager.Db.Collection(SessionsCollection).Document(toSave.sessionId).SetAsync(data);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[DataNeeds] Erro ao salvar sessão no Firestore: " + e.Message
                    + " (se for PERMISSION_DENIED, as regras do Firestore precisam liberar a coleção 'sessions')");
            }
            finally { saving = false; }
        }

        public static async void SavePlayerSummary(DataNeedsSession s)
        {
            string player = PlayerPrefs.GetString("CurrentPlayer", "");
            if (string.IsNullOrEmpty(player) || s == null) return;
            try
            {
                if (!await WaitFirebase()) return;
                await FirebaseManager.Db.Collection("players").Document(player).SetAsync(new Dictionary<string, object>
                {
                    { "participantCode", s.participantCode ?? "" },
                    { "dataNeedsStatus", s.status },
                    { "dataNeedsLastSession", s.sessionId },
                    { "dataNeedsTotal", s.total },
                }, SetOptions.MergeAll);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[DataNeeds] Erro ao salvar resumo do jogador: " + e.Message);
            }
        }

        static Dictionary<string, object> ToMap(DataNeedsSession s)
        {
            return new Dictionary<string, object>
            {
                { "session_id", s.sessionId },
                { "participant_code", s.participantCode ?? "" },
                { "turma", s.turma ?? "" },
                { "module_id", s.moduleId },
                { "app_version", s.appVersion ?? "" },
                { "content_version", s.contentVersion ?? "" },
                { "bank_version", s.bankVersion ?? "" },
                { "config_version", s.configVersion ?? "" },
                { "status", s.status },
                { "state", s.state },
                { "started_at", s.startedAt ?? "" },
                { "finished_at", s.finishedAt ?? "" },
                { "duration_s", s.durationSeconds },
                { "meeting_seed", s.meetingSeed },
                { "quiz_seed", s.quizSeed },
                { "resume_count", s.resumeCount },
                { "conversation_raw", s.conversationRaw },
                { "conversation_norm", s.conversationNorm },
                { "complete_count", s.completeCount },
                { "partial_count", s.partialCount },
                { "weak_count", s.weakCount },
                { "quiz_raw", s.quizRaw },
                { "quiz_norm", s.quizNorm },
                { "total", s.total },
                { "level", s.level ?? "" },
                { "updated_at", FieldValue.ServerTimestamp },
                { "moments", s.moments.Select(m => (object)new Dictionary<string, object>
                    {
                        { "moment_id", m.momentId },
                        { "data_need", m.dataNeed ?? "" },
                        { "position", m.position },
                        { "shown_order", m.shownOrder.Cast<object>().ToList() },
                        { "options_shown_at", m.optionsShownAt ?? "" },
                        { "chosen_option_id", m.chosenOptionId ?? "" },
                        { "quality", m.quality ?? "" },
                        { "points", m.points },
                        { "decision_s", (double)m.decisionSeconds },
                        { "confirmed_at", m.confirmedAt ?? "" },
                        { "review_s", (double)m.reviewSeconds },
                    }).ToList() },
                { "quiz", s.quiz.Select(q => (object)new Dictionary<string, object>
                    {
                        { "question_id", q.question_id },
                        { "data_need", q.data_need ?? "" },
                        { "position", q.position },
                        { "option_order", q.option_order.Cast<object>().ToList() },
                        { "attempts", q.attempts.Select(a => (object)new Dictionary<string, object>
                            {
                                { "option_id", a.option_id }, { "correct", a.correct },
                                { "at", a.at ?? "" }, { "seconds", (double)a.seconds },
                            }).ToList() },
                        { "supports", q.supports.Select(x => (object)new Dictionary<string, object>
                            {
                                { "type", x.type }, { "shown_at", x.shownAt ?? "" }, { "seconds", (double)x.seconds },
                            }).ToList() },
                        { "closed", q.closed },
                        { "correct", q.answeredCorrectly },
                        { "points", q.points },
                        { "review_s", (double)q.reviewSeconds },
                    }).ToList() },
                { "events", s.events.Select(e => (object)new Dictionary<string, object>
                    {
                        { "type", e.type }, { "category", e.category }, { "at", e.at ?? "" }, { "data", e.data ?? "" },
                    }).ToList() },
            };
        }

        // ---------- Painel do professor ----------

        public class SessionRow
        {
            public string sessionId, code, turma, status, startedAt, finishedAt;
            public double conversation, quiz, total, durationSeconds;
            public int complete, partial, weak;
            public List<MomentRow> moments = new List<MomentRow>();
            public List<QuizRow> quizItems = new List<QuizRow>();
        }

        public class MomentRow
        {
            public int position, points;
            public string chosenOptionId, quality;
        }

        public class QuizRow
        {
            public int position, points, attempts;
            public bool closed, correct;
        }

        static List<Dictionary<string, object>> Maps(Dictionary<string, object> d, string k)
        {
            var list = new List<Dictionary<string, object>>();
            if (d.TryGetValue(k, out var v) && v is System.Collections.IEnumerable items && !(v is string))
                foreach (var it in items)
                    if (it is Dictionary<string, object> m) list.Add(m);
            return list;
        }

        public static async Task<List<SessionRow>> LoadSessionsAsync()
        {
            var rows = new List<SessionRow>();
            if (!await WaitFirebase()) return rows;
            QuerySnapshot snap = await FirebaseManager.Db.Collection(SessionsCollection)
                .WhereEqualTo("module_id", "data_needs").GetSnapshotAsync();
            foreach (var doc in snap.Documents)
            {
                var d = doc.ToDictionary();
                rows.Add(new SessionRow
                {
                    sessionId = doc.Id,
                    code = Str(d, "participant_code"),
                    turma = Str(d, "turma"),
                    status = Str(d, "status"),
                    startedAt = Str(d, "started_at"),
                    finishedAt = Str(d, "finished_at"),
                    durationSeconds = Num(d, "duration_s"),
                    moments = Maps(d, "moments").Select(m => new MomentRow
                    {
                        position = (int)Num(m, "position"),
                        points = (int)Num(m, "points"),
                        chosenOptionId = Str(m, "chosen_option_id"),
                        quality = Str(m, "quality"),
                    }).OrderBy(m => m.position).ToList(),
                    quizItems = Maps(d, "quiz").Select(q => new QuizRow
                    {
                        position = (int)Num(q, "position"),
                        points = (int)Num(q, "points"),
                        attempts = Maps(q, "attempts").Count,
                        closed = q.TryGetValue("closed", out var c) && c is bool cb && cb,
                        correct = q.TryGetValue("correct", out var k) && k is bool kb && kb,
                    }).OrderBy(q => q.position).ToList(),
                    conversation = Num(d, "conversation_norm"),
                    quiz = Num(d, "quiz_norm"),
                    total = Num(d, "total"),
                    complete = (int)Num(d, "complete_count"),
                    partial = (int)Num(d, "partial_count"),
                    weak = (int)Num(d, "weak_count"),
                });
            }
            return rows;
        }

        static string Str(Dictionary<string, object> d, string k) => d.TryGetValue(k, out var v) && v != null ? v.ToString() : "";

        static double Num(Dictionary<string, object> d, string k)
        {
            if (!d.TryGetValue(k, out var v) || v == null) return 0;
            try { return Convert.ToDouble(v); } catch { return 0; }
        }
    }

    /// <summary>
    /// Código anônimo do aluno (ex.: P-4821). Gerado no primeiro login e guardado em players/{nome}.participantCode.
    /// </summary>
    public static class ParticipantCode
    {
        static string PrefKey => "ParticipantCode_" + PlayerPrefs.GetString("CurrentPlayer", "");

        public static string GetLocal()
        {
            string code = PlayerPrefs.GetString(PrefKey, "");
            if (string.IsNullOrEmpty(code))
            {
                code = "P-" + UnityEngine.Random.Range(1000, 10000);
                PlayerPrefs.SetString(PrefKey, code);
                PlayerPrefs.Save();
            }
            return code;
        }

        /// <summary>Lê o código do Firestore ou cria um novo (sem repetir). Devolve o código.</summary>
        public static async Task<string> EnsureAsync(string playerName)
        {
            if (string.IsNullOrEmpty(playerName)) return GetLocal();
            try
            {
                float waited = 0f;
                while (!FirebaseManager.IsReady && waited < 15f) { await Task.Delay(200); waited += 0.2f; }
                if (!FirebaseManager.IsReady) return GetLocal();

                var docRef = FirebaseManager.Db.Collection("players").Document(playerName);
                var snap = await docRef.GetSnapshotAsync();
                if (snap.Exists && snap.ContainsField("participantCode"))
                {
                    string existing = snap.GetValue<string>("participantCode");
                    if (!string.IsNullOrEmpty(existing))
                    {
                        PlayerPrefs.SetString("ParticipantCode_" + playerName, existing);
                        PlayerPrefs.Save();
                        return existing;
                    }
                }

                string code = null;
                string localCode = PlayerPrefs.GetString("ParticipantCode_" + playerName, "");
                for (int i = 0; i < 20 && code == null; i++)
                {
                    // Primeiro tenta o código que este aparelho já usou (para não mudar o código no meio do estudo)
                    string candidate = (i == 0 && !string.IsNullOrEmpty(localCode))
                        ? localCode : "P-" + UnityEngine.Random.Range(1000, 10000);
                    var q = await FirebaseManager.Db.Collection("players")
                        .WhereEqualTo("participantCode", candidate).Limit(1).GetSnapshotAsync();
                    if (q.Count == 0) code = candidate;
                }
                code ??= "P-" + Guid.NewGuid().ToString("N").Substring(0, 6).ToUpperInvariant();

                await docRef.SetAsync(new Dictionary<string, object> { { "participantCode", code } }, SetOptions.MergeAll);
                PlayerPrefs.SetString("ParticipantCode_" + playerName, code);
                PlayerPrefs.Save();
                return code;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[DataNeeds] Não consegui gerar o código anônimo no Firestore: " + e.Message);
                return GetLocal();
            }
        }
    }
}
