using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace RE4AI.DataNeeds
{
    public static class SessionStatus
    {
        public const string InProgress = "IN_PROGRESS";
        public const string Completed = "COMPLETED";
        public const string Incomplete = "INCOMPLETE";
    }

    /// <summary>Estados da seção 10 do roteiro do quiz, mais os da reunião.</summary>
    public static class SessionState
    {
        public const string Intro = "INTRO";
        public const string MeetingOpening = "MEETING_OPENING";
        public const string MomentActive = "MOMENT_ACTIVE";
        public const string MeetingClosing = "MEETING_CLOSING";
        public const string ReviewElicitations = "REVIEW_ELICITATIONS";
        public const string ConversationResult = "CONVERSATION_RESULT";
        public const string QuizIntro = "QUIZ_INTRO";
        public const string QuizReady = "QUIZ_READY";
        public const string QuestionActive = "QUESTION_ACTIVE";
        public const string SupportHint = "SUPPORT_HINT";
        public const string SupportGuided = "SUPPORT_GUIDED";
        public const string QuestionClosed = "QUESTION_CLOSED";
        public const string QuizCompleted = "QUIZ_COMPLETED";
        public const string ResultReview = "RESULT_REVIEW";
        public const string SessionCompleted = "SESSION_COMPLETED";
    }

    [Serializable]
    public class MomentRecord
    {
        public string momentId;
        public string dataNeed;
        public int position;
        public List<string> shownOrder = new List<string>();
        public string optionsShownAt;
        public string chosenOptionId;
        public string quality;
        public int points;
        public float decisionSeconds;
        public string confirmedAt;
        public float reviewSeconds;
    }

    [Serializable]
    public class AttemptRecord
    {
        public string option_id;
        public bool correct;
        public string at;
        public float seconds;
    }

    [Serializable]
    public class SupportRecord
    {
        public string type; // hint, guided_question, explanation, confirmation
        public string shownAt;
        public float seconds;
    }

    [Serializable]
    public class QuizRecord
    {
        public string question_id;
        public string data_need;
        public int position;
        public List<string> option_order = new List<string>();
        public List<AttemptRecord> attempts = new List<AttemptRecord>();
        public List<SupportRecord> supports = new List<SupportRecord>();
        public bool closed;
        public bool answeredCorrectly;
        public int points;
        public float reviewSeconds;

        public int Errors => attempts.Count(a => !a.correct);
        public bool WasTried(string optionId) => attempts.Any(a => a.option_id == optionId);
    }

    [Serializable]
    public class EventRecord
    {
        public string type;
        public string category; // interaction ou technical
        public string at;
        public string data;
    }

    [Serializable]
    public class DataNeedsSession
    {
        public string sessionId;
        public string participantCode;
        public string playerKey; // só local (para achar a sessão para retomar); não vai para o Firestore
        public string turma;
        public string moduleId = "data_needs";
        public string appVersion;
        public string contentVersion;
        public string bankVersion;
        public string configVersion;
        public string status = SessionStatus.InProgress;
        public string state = SessionState.Intro;
        public string startedAt;
        public string finishedAt;
        public double durationSeconds;
        public int meetingSeed;
        public int quizSeed;

        public List<MomentRecord> moments = new List<MomentRecord>();
        public int conversationRaw;
        public double conversationNorm;
        public int completeCount, partialCount, weakCount;
        public int reviewCardsSeen;

        public bool quizDrawn;
        public List<QuizRecord> quiz = new List<QuizRecord>();
        public int currentQuestion;
        public int quizRaw;
        public double quizNorm;
        public double total;
        public string level = ""; // nível ainda não definido pelo professor

        public int resumeCount;
        public List<EventRecord> events = new List<EventRecord>();

        public MomentRecord FindMoment(string momentId) => moments.Find(m => m.momentId == momentId);
        public int CompletedMoments => moments.Count(m => !string.IsNullOrEmpty(m.chosenOptionId));
        public bool MeetingDone => state != SessionState.Intro && state != SessionState.MeetingOpening
                                   && state != SessionState.MomentActive && state != SessionState.MeetingClosing;
    }

    /// <summary>
    /// Sessão atual do Data Needs. Fica num arquivo em Application.persistentDataPath (para retomar se o
    /// app fechar) e é enviada ao Firestore a cada Save().
    /// </summary>
    public static class DataNeedsSessionStore
    {
        public static DataNeedsSession Current { get; private set; }

        static string PlayerKey => Sanitize(PlayerPrefs.GetString("CurrentPlayer", "anonimo"));
        static string FilePath(string playerKey) =>
            Path.Combine(Application.persistentDataPath, $"data_needs_session_{playerKey}.json");

        public static string Now() => DateTime.UtcNow.ToString("o");

        static string Sanitize(string s)
        {
            if (string.IsNullOrEmpty(s)) return "anonimo";
            var chars = s.Trim().Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray();
            return new string(chars);
        }

        /// <summary>Sessão em andamento salva neste aparelho para o jogador atual (ou null).</summary>
        public static DataNeedsSession LoadSaved()
        {
            try
            {
                string path = FilePath(PlayerKey);
                if (!File.Exists(path)) return null;
                var s = JsonUtility.FromJson<DataNeedsSession>(File.ReadAllText(path));
                if (s == null || string.IsNullOrEmpty(s.sessionId)) return null;
                return s;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[DataNeeds] Não consegui ler a sessão salva: " + e.Message);
                return null;
            }
        }

        public static DataNeedsSession LoadInProgress()
        {
            var s = LoadSaved();
            return s != null && s.status == SessionStatus.InProgress ? s : null;
        }

        /// <summary>Garante que existe uma sessão (útil ao testar uma cena direto no Editor).</summary>
        public static DataNeedsSession EnsureCurrent()
        {
            if (Current != null) return Current;
            Current = LoadInProgress();
            if (Current == null) StartNew();
            return Current;
        }

        public static void Resume(DataNeedsSession s)
        {
            Current = s;
            s.resumeCount++;
            Log("resume", "technical", "state=" + s.state);
            Save();
        }

        public static DataNeedsSession StartNew()
        {
            var old = LoadInProgress();
            if (old != null)
            {
                old.status = SessionStatus.Incomplete;
                old.events.Add(new EventRecord { type = "abandoned", category = "technical", at = Now(), data = "nova sessão iniciada" });
                DataNeedsCloud.SaveSession(old);
            }

            var cfg = DataNeedsContentLoader.Config;
            var mod = DataNeedsContentLoader.Module;
            var rng = new System.Random();
            Current = new DataNeedsSession
            {
                sessionId = Guid.NewGuid().ToString("N"),
                participantCode = ParticipantCode.GetLocal(),
                playerKey = PlayerKey,
                turma = PlayerPrefs.GetString("CurrentTurma", ""),
                appVersion = Application.version,
                contentVersion = mod != null ? mod.contentVersion : "",
                bankVersion = cfg.bankVersion,
                configVersion = cfg.configVersion,
                startedAt = Now(),
                meetingSeed = rng.Next(1, int.MaxValue),
                quizSeed = rng.Next(1, int.MaxValue),
            };
            Log("session_started", "interaction", "");
            Save();
            return Current;
        }

        public static void SetState(string state)
        {
            if (Current == null) return;
            Current.state = state;
            Log("state", "interaction", state);
        }

        public static void Log(string type, string category, string data)
        {
            if (Current == null) return;
            Current.events.Add(new EventRecord { type = type, category = category, at = Now(), data = data ?? "" });
        }

        /// <summary>Recalcula as notas a partir das escolhas e tentativas registradas.</summary>
        public static void Recalculate()
        {
            var s = Current;
            if (s == null) return;
            var mod = DataNeedsContentLoader.Module;
            var cfg = DataNeedsContentLoader.Config;
            var chosen = s.moments.Where(m => !string.IsNullOrEmpty(m.chosenOptionId)).ToList();
            s.conversationRaw = chosen.Sum(m => m.points);
            s.completeCount = chosen.Count(m => m.quality == "complete");
            s.partialCount = chosen.Count(m => m.quality == "partial");
            s.weakCount = chosen.Count(m => m.quality == "weak");
            if (mod != null) s.conversationNorm = DataNeedsScoring.Conversation(s.conversationRaw, mod, cfg);
            s.quizRaw = s.quiz.Where(q => q.closed).Sum(q => q.points);
            s.quizNorm = DataNeedsScoring.Quiz(s.quizRaw, cfg);
            s.total = s.conversationNorm + s.quizNorm;
        }

        public static void Save()
        {
            var s = Current;
            if (s == null) return;
            Recalculate();
            try
            {
                File.WriteAllText(FilePath(s.playerKey ?? PlayerKey), JsonUtility.ToJson(s));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[DataNeeds] Não consegui salvar a sessão no aparelho: " + e.Message);
            }
            DataNeedsCloud.SaveSession(s);
        }

        public static void Complete()
        {
            var s = Current;
            if (s == null) return;
            if (s.status != SessionStatus.Completed)
            {
                s.status = SessionStatus.Completed;
                s.finishedAt = Now();
                if (DateTime.TryParse(s.startedAt, null, System.Globalization.DateTimeStyles.RoundtripKind, out var start))
                    s.durationSeconds = (DateTime.UtcNow - start).TotalSeconds;
                Log("session_completed", "interaction", "");
            }
            Save();
            DataNeedsCloud.SavePlayerSummary(s);
        }
    }
}
