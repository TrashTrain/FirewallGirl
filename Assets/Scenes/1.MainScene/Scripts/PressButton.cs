using UnityEngine;

public class PressButton : MonoBehaviour
{
    public GameObject pressButtonText;
    public StartMenu startMenu;

    public void OnPressButtonClick()
    {
        pressButtonText.SetActive(false);
        startMenu.gameObject.SetActive(true);
    }
}
