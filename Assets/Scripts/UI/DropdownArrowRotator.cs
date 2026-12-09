using UnityEngine;

// A Unity NÃO reaproveita o "Template" quando o dropdown abre — ela clona ele
// num objeto novo chamado "Dropdown List", em algum lugar dentro do Canvas raiz,
// e destrói esse clone quando fecha. Aqui a gente procura esse clone (em qualquer
// nível, não só filho direto) a cada frame, e gira a seta de acordo com ele existir.
public class DropdownArrowRotator : MonoBehaviour
{
    [SerializeField] private RectTransform arrow;
    [SerializeField] private Transform canvasRoot;

    private bool estavaAberto;

    private void Update()
    {
        if (arrow == null || canvasRoot == null) return;

        bool aberto = FindByNameRecursive(canvasRoot, "Dropdown List") != null;
        if (aberto == estavaAberto) return; // só mexe quando o estado realmente muda

        estavaAberto = aberto;
        arrow.localRotation = aberto ? Quaternion.Euler(0, 0, 180) : Quaternion.identity;
    }

    private static Transform FindByNameRecursive(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name) return child;
            Transform found = FindByNameRecursive(child, name);
            if (found != null) return found;
        }
        return null;
    }
}