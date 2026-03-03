using UnityEngine;
using TMPro;

public class LevelDropdownController : MonoBehaviour
{
    public TMP_Dropdown dropdown;
    public GameObject[] levelPanels; 
    // Order of panels must match the dropdown order

    void Start()
    {
        dropdown.onValueChanged.AddListener(OnDropdownChanged);
        ShowPanel(dropdown.value);
    }

    void OnDropdownChanged(int index)
    {
        ShowPanel(index);
    }

    void ShowPanel(int index)
    {
        for (int i = 0; i < levelPanels.Length; i++)
        {
            levelPanels[i].SetActive(i == index);
        }
    }
}
