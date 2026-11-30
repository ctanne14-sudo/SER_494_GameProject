using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

public class MaterialRewardDisplay : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text listText;
    [SerializeField] private string heading = "Materials Found";
    [SerializeField] private float displayDuration = 3f;

    private Coroutine hideRoutine;

    private void Awake()
    {
        if (panel != null)
        {
            panel.SetActive(false);
        }
    }

    /// <summary>Call this with the dictionary you built (itemId -> amount gained).</summary>
    public void Show(IReadOnlyDictionary<string, int> materials)
    {
        if (panel == null || listText == null || materials == null || materials.Count == 0)
        {
            return;
        }

        var builder = new StringBuilder();
        builder.AppendLine("<size=20><color=#E0A93B>" + heading.ToUpper() + "</color></size>");
        foreach (KeyValuePair<string, int> entry in materials)
        {
            builder.Append('+').Append(entry.Value).Append(' ').AppendLine(GetDisplayName(entry.Key));
        }

        listText.text = builder.ToString().TrimEnd();
        panel.SetActive(true);

        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
        }
        hideRoutine = StartCoroutine(HideAfterDelay());
    }

    public void Hide()
    {
        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
            hideRoutine = null;
        }
        if (panel != null)
        {
            panel.SetActive(false);
        }
    }

    private IEnumerator HideAfterDelay()
    {
        // Unscaled so it still works if the game is paused or timeScale is 0.
        yield return new WaitForSecondsRealtime(displayDuration);
        hideRoutine = null;
        panel.SetActive(false);
    }

    // Swap this for your catalog's display name if InventoryItemPresentation has one,
    // e.g. look the item up in InventoryPresentationCatalog.AllKnownItems by ItemId.
    private static string GetDisplayName(string itemId)
    {
        return itemId;
    }
}
