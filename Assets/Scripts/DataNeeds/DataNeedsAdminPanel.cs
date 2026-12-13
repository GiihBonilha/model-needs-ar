using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RE4AI.DataNeeds
{
    /// <summary>
    /// Botão amarelo "Data Needs" no painel do professor (AdminScene) e as telas aprovadas:
    /// 5.1 lista de sessões (resumo, filtro por turma, concluídas e incompletas, Copiar CSV, Atualizar),
    /// 5.2 média por turma e 5.3 detalhe do aluno. Os alunos aparecem só pelo código anônimo.
    /// </summary>
    public class DataNeedsAdminPanel : MonoBehaviour
    {
        const string AllTurmas = "";

        DNPage page;
        List<DataNeedsCloud.SessionRow> rows = new List<DataNeedsCloud.SessionRow>();
        string turmaFilter = AllTurmas;
        bool loading;
        TextMeshProUGUI toast;

        RectTransform openButton, buttonCanvas;

        void Start()
        {
            DNUI.EnsureEventSystem();
            buttonCanvas = DNUI.MakeCanvas("DataNeedsAdminButtonCanvas", 50);
            var safe = DNUI.SafeArea(buttonCanvas);
            var open = DNUI.Btn(safe, "Data Needs", DNUI.ButtonStyle.Yellow, Open, 96, "DataNeedsButton", "arrow-right");
            openButton = open.GetComponent<RectTransform>();
            // Provisório até achar o "Sair": canto de cima, à direita (longe da barra de navegação)
            DNUI.Anchor(openButton, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-48, -230), new Vector2(360, 96));
            StartCoroutine(PlaceBelowExit());
        }

        /// <summary>Coloca o botão logo abaixo do "Sair" do cabeçalho, alinhado à direita, ao lado do "Olá, Professor!".</summary>
        System.Collections.IEnumerator PlaceBelowExit()
        {
            yield return null;
            yield return null;
            var sair = GameObject.Find("BotaoSair");
            if (sair == null) yield break;
            var srt = sair.GetComponent<RectTransform>();
            var corners = new Vector3[4];
            srt.GetWorldCorners(corners); // 0 = baixo-esq, 3 = baixo-dir
            var cv = srt.GetComponentInParent<Canvas>();
            Camera cam = cv != null && cv.renderMode != RenderMode.ScreenSpaceOverlay ? cv.worldCamera : null;
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, corners[3]);
            var parent = (RectTransform)openButton.parent;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, null, out var local)) yield break;
            // local é relativo ao pivô do pai; converte para âncora no canto de cima à direita
            var r = parent.rect;
            float fromRight = r.xMax - local.x;
            float fromTop = r.yMax - local.y;
            DNUI.Anchor(openButton, new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-Mathf.Max(36f, fromRight), -(fromTop + 18f)), new Vector2(360, 96));
        }

        void Open()
        {
            if (page == null) page = new DNPage("DataNeedsAdminCanvas", 60);
            page.Canvas.gameObject.SetActive(true);
            buttonCanvas.gameObject.SetActive(false);
            turmaFilter = AllTurmas;
            ShowList();
            _ = Load();
        }

        void Close()
        {
            if (page != null) page.Canvas.gameObject.SetActive(false);
            if (buttonCanvas != null) buttonCanvas.gameObject.SetActive(true);
        }

        async Task Load()
        {
            if (loading) return;
            loading = true;
            try
            {
                while (!FirebaseManager.IsReady) await Task.Delay(100);
                rows = await DataNeedsCloud.LoadSessionsAsync() ?? new List<DataNeedsCloud.SessionRow>();
            }
            catch (Exception e)
            {
                Debug.LogError("[DataNeeds] Erro ao carregar sessões: " + e.Message);
            }
            finally { loading = false; }
            if (this == null || page == null || !page.Canvas.gameObject.activeSelf) return;
            ShowList();
        }

        static bool IsDone(DataNeedsCloud.SessionRow r) => r.status == SessionStatus.Completed;
        static string Fmt(double v) => DataNeedsScoring.Display(v).ToString();
        static string Turma(string t) => string.IsNullOrEmpty(t) ? "–" : t;

        // ================================================================ 5.1 lista de sessões

        // Mesmo fundo do painel do professor: faixa azul em cima, azul-claro embaixo
        const float Band = 600f;

        // larguras das colunas da tabela (somam a largura útil do cartão: 888)
        static readonly float[] Cols = { 220, 180, 176, 120, 144 };

        void ShowList()
        {
            page.NewBack("Painel do professor", Close, false, Band);
            var c = page.Content;

            var head = DNUI.Column(c, 6, -1, "Head");
            DNPage.Title(head, "Data Needs", DNUI.FH1);
            DNUI.Label(head, loading ? "Carregando sessões…" : "Sessões do estudo. Os alunos aparecem só pelo código anônimo.", DNUI.FCap, DNUI.TextGray);

            var filtered = rows.Where(r => turmaFilter == AllTurmas || r.turma == turmaFilter).ToList();
            var done = filtered.Where(IsDone).OrderByDescending(r => r.total).ToList();
            var other = filtered.Where(r => !IsDone(r)).OrderByDescending(r => r.startedAt).ToList();

            var tiles = DNUI.Row(c, 24, TextAnchor.UpperLeft, "Tiles");
            tiles.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true;
            Tile(tiles, done.Count.ToString(), "Concluídas");
            Tile(tiles, other.Count.ToString(), "Incompletas");
            Tile(tiles, done.Count > 0 ? Fmt(done.Average(r => r.total)) : "–", "Média total");

            // Filtro por turma: chips com a largura do texto, quebrando a linha
            var turmas = new List<string> { AllTurmas };
            turmas.AddRange(rows.Select(r => r.turma).Where(t => !string.IsNullOrEmpty(t)).Distinct().OrderBy(t => t));
            var chips = DNUI.Node("Chips", c);
            chips.gameObject.AddComponent<DNFlowLayout>().spacing = 24;
            foreach (var t in turmas)
            {
                bool sel = t == turmaFilter;
                var chip = DNUI.Pill(chips, t == AllTurmas ? "Todas as turmas" : t, sel ? DNUI.Blue : DNUI.Surface, sel ? DNUI.White : DNUI.Text, DNUI.FCap, "Chip");
                chip.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(42, 42, 24, 24);
                string captured = t;
                chip.gameObject.AddComponent<Button>().onClick.AddListener(() => { turmaFilter = captured; ShowList(); });
            }

            var table = DNUI.Column(c, 0, -1, "Table");
            TableRow(table, "Código", "Turma", "Conversa", "Quiz", "Total", true, null, null);
            foreach (var r in done)
            {
                var rr = r;
                TableRow(table, r.code, Turma(r.turma), Fmt(r.conversation), Fmt(r.quiz), Fmt(r.total), false, null, () => ShowDetail(rr));
            }
            if (done.Count == 0 && !loading)
                DNUI.Label(table, "Nenhuma sessão concluída ainda.", DNUI.FSmall, DNUI.TextGray).margin = new Vector4(0, 24, 0, 0);

            if (other.Count > 0)
            {
                DNUI.Label(c, "Incompletas", DNUI.FText, DNUI.Text, true);
                var inc = DNUI.Column(c, 0, -1, "Incompletas");
                foreach (var r in other)
                {
                    var rr = r;
                    bool hasConv = r.moments.Any(m => !string.IsNullOrEmpty(m.chosenOptionId));
                    bool hasQuiz = r.quizItems.Any(q => q.closed);
                    TableRow(inc, r.code, Turma(r.turma), hasConv ? Fmt(r.conversation) : "—", hasQuiz ? Fmt(r.quiz) : "—",
                        null, false, "Incompl.", () => ShowDetail(rr));
                }
            }

            toast = DNUI.Label(c, "", DNUI.FCap, DNUI.GreenText, true, TextAlignmentOptions.Center, "Toast");

            DNUI.Btn(page.Footer, "Média por turma", DNUI.ButtonStyle.Secondary, ShowTurmas, DNUI.BtnH, "Turmas", "arrow-right");
            var nav = DNUI.Row(page.Footer, 30, TextAnchor.MiddleCenter, "Actions");
            var csv = DNUI.Btn(nav, "Copiar CSV", DNUI.ButtonStyle.Secondary, CopyCsv);
            DNUI.Size(csv, -1, DNUI.BtnH, 1, DNUI.BtnH);
            var upd = DNUI.Btn(nav, "Atualizar", DNUI.ButtonStyle.Primary, () => { ShowList(); _ = Load(); });
            DNUI.Size(upd, -1, DNUI.BtnH, 1, DNUI.BtnH);
            page.ScrollTop();
        }

        static void Tile(RectTransform row, string value, string label)
        {
            var box = DNUI.Box(row, "Tile", DNUI.Surface, 42);
            DNUI.VLayout(box.gameObject, 6, new RectOffset(30, 30, 30, 30));
            DNUI.Size(box, 0, -1, 1);
            var v = DNUI.Label(box.transform, value, DNUI.FH2, DNUI.Text, true);
            v.enableWordWrapping = false;
            DNUI.Label(box.transform, label, DNUI.FTiny, DNUI.TextGray);
        }

        static void TableRow(RectTransform parent, string code, string turma, string conv, string quiz, string total,
            bool head, string pill, Action onClick)
        {
            var rowImg = DNUI.Box(parent, head ? "Header" : "Row", new Color(1, 1, 1, 0.001f));
            var row = rowImg.transform;
            DNUI.HLayout(row.gameObject, 12, new RectOffset(0, 0, head ? 12 : 30, head ? 18 : 30), TextAnchor.MiddleLeft);
            float size = head ? DNUI.FTiny : DNUI.FSmall;
            var gray = DNUI.TextGray;
            Cell(row, code, size, head ? gray : DNUI.Text, !head, Cols[0], TextAlignmentOptions.Left);
            Cell(row, turma, size, gray, false, Cols[1], TextAlignmentOptions.Left);
            Cell(row, conv, size, head ? gray : DNUI.Text, false, Cols[2], TextAlignmentOptions.Right);
            Cell(row, quiz, size, head ? gray : DNUI.Text, false, Cols[3], TextAlignmentOptions.Right);
            if (pill != null)
            {
                var holder = DNUI.Node("PillCell", row);
                DNUI.HLayout(holder.gameObject, 0, null, TextAnchor.MiddleRight);
                DNUI.Size(holder, Cols[4], -1, 0);
                DNUI.Pill(holder, pill, DNUI.YellowLight, DNUI.YellowText, DNUI.FTiny - 3);
            }
            else Cell(row, total, head ? size : DNUI.FText, head ? gray : DNUI.Blue, !head, Cols[4], TextAlignmentOptions.Right);

            DNUI.Divider(parent);
            if (onClick != null)
            {
                var b = row.gameObject.AddComponent<Button>();
                b.targetGraphic = rowImg;
                b.onClick.AddListener(() => onClick());
            }
        }

        static void Cell(Transform row, string text, float size, Color color, bool bold, float width, TextAlignmentOptions align)
        {
            var l = DNUI.Label(row, text ?? "", size, color, bold, align);
            l.enableWordWrapping = false;
            l.overflowMode = TextOverflowModes.Ellipsis;
            var le = DNUI.Size(l, width, -1, 1);
            le.minWidth = 0;
        }

        void CopyCsv()
        {
            var sb = new StringBuilder();
            sb.Append("codigo,turma,status,inicio,fim,duracao_min,conversa,quiz,total,completas,parciais,fracas");
            for (int i = 1; i <= 7; i++) sb.Append($",m{i}_opcao,m{i}_pontos");
            for (int i = 1; i <= 7; i++) sb.Append($",q{i}_tentativas,q{i}_pontos");
            sb.AppendLine(",sessao");
            foreach (var r in rows)
            {
                sb.Append(string.Join(",", Csv(r.code), Csv(r.turma), r.status, r.startedAt, r.finishedAt,
                    (r.durationSeconds / 60.0).ToString("0.0", CultureInfo.InvariantCulture),
                    Fmt(r.conversation), Fmt(r.quiz), Fmt(r.total), r.complete, r.partial, r.weak));
                for (int i = 1; i <= 7; i++)
                {
                    var m = r.moments.FirstOrDefault(x => x.position == i);
                    sb.Append(",").Append(m != null ? OptionLetter(m.chosenOptionId) : "").Append(",").Append(m != null && !string.IsNullOrEmpty(m.chosenOptionId) ? m.points.ToString() : "");
                }
                for (int i = 1; i <= 7; i++)
                {
                    var q = r.quizItems.FirstOrDefault(x => x.position == i);
                    sb.Append(",").Append(q != null && q.closed ? q.attempts.ToString() : "").Append(",").Append(q != null && q.closed ? q.points.ToString() : "");
                }
                sb.AppendLine("," + r.sessionId);
            }
            GUIUtility.systemCopyBuffer = sb.ToString();
            if (toast != null) toast.text = "CSV copiado (" + rows.Count + " sessões). Cole numa planilha.";
        }

        static string Csv(string s) => string.IsNullOrEmpty(s) ? "" : s.Contains(",") || s.Contains("\"") ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;

        static string OptionLetter(string optionId)
        {
            if (string.IsNullOrEmpty(optionId)) return "";
            int i = optionId.LastIndexOf('-');
            return i >= 0 && i < optionId.Length - 1 ? optionId.Substring(i + 1) : optionId;
        }

        // ================================================================ 5.2 média por turma

        void ShowTurmas()
        {
            page.NewBack("Voltar", ShowList, false, Band);
            var c = page.Content;
            var head = DNUI.Column(c, 6, -1, "Head");
            DNPage.Title(head, "Média por turma", DNUI.FH1);
            DNUI.Label(head, "Resumo para comparar turmas. Só entram as sessões concluídas.", DNUI.FCap, DNUI.TextGray);

            var done = rows.Where(IsDone).ToList();
            if (done.Count == 0) DNUI.Label(c, "Nenhuma sessão concluída ainda.", DNUI.FSmall, DNUI.TextGray);

            foreach (var g in done.GroupBy(r => Turma(r.turma)).OrderBy(g => g.Key))
            {
                var card = DNUI.Card(c, DNUI.Surface, 42, 36, 24, "Turma");
                var top = DNUI.Row(card, 24, TextAnchor.MiddleLeft, "Top");
                var n = DNUI.Label(top, g.Key, DNUI.FBody, DNUI.Text, true);
                DNUI.Size(n, -1, -1, 1);
                DNUI.Label(top, g.Count() + (g.Count() == 1 ? " concluída" : " concluídas"), DNUI.FCap, DNUI.TextGray, false, TextAlignmentOptions.Right);
                double avg = g.Average(r => r.total);
                DNUI.Label(card, $"<size=84><b><color=#388AF8>{Fmt(avg)}</color></b></size>  de 1000 em média", DNUI.FSmall, DNUI.TextGray);
                DNUI.Bar(card, (float)(avg / 1000.0), DNUI.Blue, DNUI.White, 24);
                var pills = DNUI.Row(card, 18, TextAnchor.MiddleLeft, "Pills");
                DNUI.Pill(pills, "Conversa " + Fmt(g.Average(r => r.conversation)), DNUI.White, DNUI.Text, DNUI.FTiny);
                DNUI.Pill(pills, "Quiz " + Fmt(g.Average(r => r.quiz)), DNUI.White, DNUI.Text, DNUI.FTiny);
            }

            var moments = done.SelectMany(r => r.moments).Where(m => !string.IsNullOrEmpty(m.chosenOptionId)).ToList();
            DNUI.Label(c, "Escolhas na conversa (todas as turmas)", DNUI.FText, DNUI.Text, true);
            int mTotal = Math.Max(1, moments.Count);
            StatRow(c, "Completas", moments.Count(m => m.quality == "complete") / (float)mTotal, DNUI.Green);
            StatRow(c, "Parciais", moments.Count(m => m.quality == "partial") / (float)mTotal, DNUI.Yellow);
            StatRow(c, "Fracas", moments.Count(m => m.quality == "weak") / (float)mTotal, DNUI.Red);

            var quiz = done.SelectMany(r => r.quizItems).Where(q => q.closed).ToList();
            DNUI.Label(c, "Quiz", DNUI.FText, DNUI.Text, true);
            int qTotal = Math.Max(1, quiz.Count);
            StatRow(c, "De primeira", quiz.Count(q => q.correct && q.attempts == 1) / (float)qTotal, DNUI.Green);
            StatRow(c, "Com dica", quiz.Count(q => q.correct && q.attempts == 2) / (float)qTotal, DNUI.Yellow);
            StatRow(c, "Com guiada", quiz.Count(q => q.correct && q.attempts == 3) / (float)qTotal, DNUI.BlueMid);
            StatRow(c, "Explicação", quiz.Count(q => !q.correct) / (float)qTotal, DNUI.Red);
            page.ScrollTop();
        }

        static void StatRow(RectTransform parent, string label, float pct, Color color)
        {
            var row = DNUI.Row(parent, 24, TextAnchor.MiddleLeft, "Stat");
            var l = DNUI.Label(row, label, DNUI.FSmall, DNUI.Text);
            l.enableWordWrapping = false;
            DNUI.Size(l, 260, -1, 0);
            var holder = DNUI.Node("BarHolder", row);
            DNUI.VLayout(holder.gameObject, 0, null, TextAnchor.MiddleLeft);
            DNUI.Size(holder, -1, 30, 1);
            DNUI.Bar(holder, pct, color, DNUI.Surface, 30);
            var v = DNUI.Label(row, Mathf.RoundToInt(pct * 100) + "%", DNUI.FSmall, DNUI.Text, true, TextAlignmentOptions.Right);
            v.enableWordWrapping = false;
            DNUI.Size(v, 110, -1, 0);
        }

        // ================================================================ 5.3 detalhe do aluno

        void ShowDetail(DataNeedsCloud.SessionRow r)
        {
            page.NewBack("Voltar", ShowList, false, Band);
            var c = page.Content;
            bool done = IsDone(r);

            var top = DNUI.Row(c, 24, TextAnchor.UpperLeft, "Top");
            var col = DNUI.Column(top, 6);
            DNPage.Title(col, r.code, DNUI.FH1);
            DNUI.Label(col, Subtitle(r), DNUI.FCap, DNUI.TextGray);
            if (done) DNUI.Pill(top, Fmt(r.total) + " / 1000", DNUI.BlueLight, DNUI.BlueDark);
            else DNUI.Pill(top, "Incompl.", DNUI.YellowLight, DNUI.YellowText);

            var tiles = DNUI.Row(c, 24, TextAnchor.UpperLeft, "Tiles");
            tiles.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true;
            Tile(tiles, Fmt(r.conversation), "Conversa (0-400)");
            Tile(tiles, Fmt(r.quiz), "Quiz (0-600)");

            DNUI.Label(c, "Conversa por momento", DNUI.FText, DNUI.Text, true);
            var mList = DNUI.Column(c, 0, -1, "Momentos");
            for (int i = 1; i <= 7; i++)
            {
                var m = r.moments.FirstOrDefault(x => x.position == i);
                bool chosen = m != null && !string.IsNullOrEmpty(m.chosenOptionId);
                DetailRow(mList, i, chosen ? "Opção " + OptionLetter(m.chosenOptionId) : "Não respondido", row =>
                {
                    if (!chosen) return;
                    DNUI.QualityColors(m.quality, out var bg, out var fg);
                    DNUI.Pill(row, DNUI.QualityShort(m.quality), bg, fg, DNUI.FTiny);
                }, chosen ? m.points.ToString() : "—");
            }

            DNUI.Label(c, "Quiz por questão", DNUI.FText, DNUI.Text, true);
            var qList = DNUI.Column(c, 0, -1, "Quiz");
            int count = Math.Max(7, r.quizItems.Count);
            for (int i = 1; i <= count; i++)
            {
                var q = r.quizItems.FirstOrDefault(x => x.position == i);
                string text, support;
                if (q == null || !q.closed) { text = "Não respondida"; support = "—"; }
                else if (q.correct)
                {
                    text = q.attempts + "ª tentativa";
                    support = q.attempts == 1 ? "—" : q.attempts == 2 ? "dica" : "guiada";
                }
                else { text = "Não acertou"; support = "explicação"; }
                DetailRow(qList, i, text, row =>
                {
                    var s = DNUI.Label(row, support, DNUI.FTiny, DNUI.TextGray, false, TextAlignmentOptions.Right);
                    s.enableWordWrapping = false;
                    DNUI.Size(s, 180, -1, 0);
                }, q != null && q.closed ? q.points.ToString() : "—");
            }
            page.ScrollTop();
        }

        static string Subtitle(DataNeedsCloud.SessionRow r)
        {
            var parts = new List<string> { Turma(r.turma) };
            if (IsDone(r))
            {
                if (DateTime.TryParse(r.finishedAt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt))
                    parts.Add("concluída em " + dt.ToLocalTime().ToString("dd/MM"));
                else parts.Add("concluída");
                if (r.durationSeconds > 0) parts.Add(Mathf.Max(1, Mathf.RoundToInt((float)(r.durationSeconds / 60.0))) + " min");
            }
            else
            {
                parts.Add(r.status == SessionStatus.InProgress ? "em andamento" : "incompleta");
                if (DateTime.TryParse(r.startedAt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var st))
                    parts.Add("início " + st.ToLocalTime().ToString("dd/MM"));
            }
            return string.Join(" · ", parts);
        }

        static void DetailRow(RectTransform parent, int n, string text, Action<RectTransform> middle, string points)
        {
            var row = DNUI.Row(parent, 24, TextAnchor.MiddleLeft, "Row");
            row.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(0, 0, 24, 24);
            var badge = DNUI.Box(row, "Num", DNUI.BlueLight, 27);
            var le = DNUI.Size(badge, 84, 84, 0, 84);
            le.minWidth = 84;
            var num = DNUI.Label(badge.transform, n.ToString(), DNUI.FCap, DNUI.BlueDark, true, TextAlignmentOptions.Center);
            DNUI.Stretch(num.rectTransform);
            var t = DNUI.Label(row, text, DNUI.FSmall, DNUI.Text);
            DNUI.Size(t, -1, -1, 1);
            middle?.Invoke(row);
            var p = DNUI.Label(row, points, DNUI.FSmall, DNUI.Text, true, TextAlignmentOptions.Right);
            p.enableWordWrapping = false;
            DNUI.Size(p, 96, -1, 0);
            DNUI.Divider(parent);
        }
    }
}