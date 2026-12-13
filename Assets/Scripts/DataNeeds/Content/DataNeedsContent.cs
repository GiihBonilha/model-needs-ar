using System;
using System.Collections.Generic;

// Modelos do conteúdo do Data Needs. Os campos têm o MESMO nome das chaves dos arquivos JSON
// em Assets/Resources/DataNeeds/ (o JsonUtility depende disso). Para mudar textos, edite os JSON.
namespace RE4AI.DataNeeds
{
    [Serializable]
    public class ScriptLine
    {
        public string speaker; // cliente, marina, mascote, participante
        public string text;
        public string animation; // opcional (ex.: "talk"); vazio = animação de fala padrão
        public string style;     // opcional: "highlight" = cartão amarelo na introdução
        public string icon;      // opcional: ícone da linha (chat, list, lock, eye...)
    }

    [Serializable]
    public class SpeakerInfo
    {
        public string id;
        public string displayName;
    }

    [Serializable]
    public class MissionDetails
    {
        public string missionLabel;
        public string title;
        public string cardDescription;
        public string scenarioTitle;
        public string scenario;
        public List<string> chips = new List<string>();
        public string startButton;
    }

    [Serializable]
    public class IntroCard
    {
        public string id;
        public string title;
        public string subtitle;
        public string body;
        public int points;
    }

    [Serializable]
    public class IntroStep
    {
        public string id;
        public string layout; // lines, participants, levels, rules
        public string tag;
        public string title;
        public List<ScriptLine> lines = new List<ScriptLine>();
        public List<IntroCard> cards = new List<IntroCard>();
        public string note;
        public string buttonLabel;
    }

    [Serializable]
    public class ElicitationOption
    {
        public string optionId;
        public string quality; // complete, partial, weak
        public int points;
        public string question;
        public List<ScriptLine> responseLines = new List<ScriptLine>();
        public string feedback;
    }

    [Serializable]
    public class Moment
    {
        public string momentId;   // interno, nunca aparece ao aluno
        public string dataNeed;   // interno, nunca aparece ao aluno
        public string contextSummary;
        public List<ScriptLine> contextLines = new List<ScriptLine>();
        public List<ElicitationOption> options = new List<ElicitationOption>();

        public ElicitationOption FindOption(string optionId) => options.Find(o => o.optionId == optionId);

        public ElicitationOption BestOption()
        {
            ElicitationOption best = null;
            foreach (var o in options)
                if (best == null || o.points > best.points) best = o;
            return best;
        }
    }

    [Serializable]
    public class QuizTexts
    {
        public string intro;
        public string introNote;
        public string supportIdle;
        public string afterError1;
        public string afterError2;
        public string afterError3;
        public string finalLine;
    }

    [Serializable]
    public class ModuleDefinition
    {
        public string moduleId;
        public string contentVersion;
        public string title;
        public List<SpeakerInfo> speakers = new List<SpeakerInfo>();
        public MissionDetails details = new MissionDetails();
        public List<IntroStep> introSteps = new List<IntroStep>();
        public List<ScriptLine> meetingOpening = new List<ScriptLine>();
        public List<Moment> moments = new List<Moment>();
        public List<ScriptLine> meetingClosing = new List<ScriptLine>();
        public QuizTexts quizTexts = new QuizTexts();

        public string SpeakerName(string id)
        {
            var s = speakers.Find(x => x.id == id);
            return s != null ? s.displayName : id;
        }

        public Moment FindMoment(string momentId) => moments.Find(m => m.momentId == momentId);
    }

    [Serializable]
    public class QuizOption
    {
        public string option_id;
        public string text;
    }

    [Serializable]
    public class QuizQuestion
    {
        public string question_id;
        public string data_need;
        public string scenario;
        public string statement;
        public List<QuizOption> options = new List<QuizOption>();
        public string correct_option_id;
        public string hint;
        public string guided_question;
        public string explanation;
        public string confirmation;
        public string version;
        public bool active = true;

        public QuizOption FindOption(string id) => options.Find(o => o.option_id == id);
    }

    [Serializable]
    public class QuestionBank
    {
        public string bankId;
        public string version;
        public List<QuizQuestion> questions = new List<QuizQuestion>();

        public QuizQuestion Find(string id) => questions.Find(q => q.question_id == id);
    }

    [Serializable]
    public class DataNeedsConfig
    {
        public string configVersion = "1";
        public string moduleFile = "data_needs";
        public string questionBankFile = "data_needs_bank_v1";
        public string bankVersion = "1";
        public int questionsPerSession = 7;
        public int optionsPerQuestion = 4;
        public int maxQuestionsPerDataNeed = 2;
        public List<int> attemptPoints = new List<int> { 80, 65, 50, 35 };
        public int maxErrors = 3;
        public int conversationWeight = 400;
        public int quizWeight = 600;
        public bool showRankingToParticipant = false;
        public bool randomizeQuestions = true;
        public bool randomizeOptions = true;
        public bool randomizeMomentOptions = true;
    }
}
