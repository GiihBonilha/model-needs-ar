using UnityEngine;
using UnityEngine.UI;

namespace RE4AI.DataNeeds
{
    /// <summary>
    /// Layout que coloca os filhos lado a lado e quebra a linha quando não cabem
    /// (chips do cenário e filtro de turmas). Cada filho usa a largura preferida dele.
    /// </summary>
    public class DNFlowLayout : LayoutGroup
    {
        public float spacing = 24f;
        public float lineSpacing = 24f;
        float totalHeight;

        public override void CalculateLayoutInputHorizontal()
        {
            base.CalculateLayoutInputHorizontal();
            SetLayoutInputForAxis(padding.horizontal, padding.horizontal, 1, 0);
        }

        public override void CalculateLayoutInputVertical()
        {
            totalHeight = Arrange(false);
            SetLayoutInputForAxis(totalHeight, totalHeight, -1, 1);
        }

        public override void SetLayoutHorizontal() => Arrange(true);
        public override void SetLayoutVertical() => Arrange(true);

        float Arrange(bool apply)
        {
            float width = rectTransform.rect.width - padding.horizontal;
            float x = 0, y = padding.top, lineH = 0;
            for (int i = 0; i < rectChildren.Count; i++)
            {
                var child = rectChildren[i];
                float w = Mathf.Min(LayoutUtility.GetPreferredWidth(child), width);
                float h = LayoutUtility.GetPreferredHeight(child);
                if (x > 0 && x + w > width)
                {
                    x = 0;
                    y += lineH + lineSpacing;
                    lineH = 0;
                }
                if (apply)
                {
                    SetChildAlongAxis(child, 0, padding.left + x, w);
                    SetChildAlongAxis(child, 1, y, h);
                }
                x += w + spacing;
                lineH = Mathf.Max(lineH, h);
            }
            return y + lineH + padding.bottom;
        }
    }
}
