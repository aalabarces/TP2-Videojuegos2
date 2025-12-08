using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.UI;

public class MenuManager : MonoBehaviour
{
    [SerializeField] TMPro.TextMeshProUGUI maxScoreText;
    [SerializeField] TMPro.TextMeshProUGUI deathCountText;
    [SerializeField] private Button buttonStart;
    [SerializeField] private Button buttonContinue;
    [SerializeField] private Button buttonExit;
    [SerializeField] private Button buttonConfig;
    [SerializeField] private Button buttonBack;
    [SerializeField] private GameObject logo;
    [SerializeField] private GameObject controlsPanel;
    [SerializeField] private GameObject cheats;
    [SerializeField] private GameObject notPlayedBeforeWarning;
    [SerializeField] private GameObject optionsPanel;
    [SerializeField] private Slider sliderMasterVolume;
    [SerializeField] private Slider sliderMusicVolume;
    [SerializeField] private Slider sliderFXVolume;
    [SerializeField] private TMPro.TextMeshProUGUI loadingText;
    [SerializeField] private TMPro.TextMeshProUGUI shadersText;
    [SerializeField] private TMPro.TextMeshProUGUI clickToStartText;
    private bool skipLoading = false;

    void Awake()
    {
        buttonContinue.gameObject.SetActive(PlayerPrefs.HasKey("currentLevel"));
    }

    void Start()
    {
        getVolumeSettingsFromPrefsAndApply();

        AudioManager.Instance.PlaySound("Music_Menu");
        if (buttonStart != null) buttonStart.onClick.AddListener(() =>
        {
            if (!PlayerPrefs.HasKey("hasPlayed") && !PlayerPrefs.HasKey("seenControls"))
            {
                notPlayedBeforeWarning.SetActive(true);
            }
            else
            {
                Debug.Log("Start Game clicked");
                GlobalSceneManager.Instance.StartNewGame();
            }
        });
        if (buttonConfig != null) buttonConfig.onClick.AddListener(ShowControls);
        if (buttonBack != null) buttonBack.onClick.AddListener(ShowStartScreen);
        if (buttonContinue != null) buttonContinue.onClick.AddListener(() =>
        {
            Debug.Log("Continue Game clicked");
            Debug.Log("Saved Level: " + PlayerPrefs.GetFloat("currentLevel"));
            GlobalSceneManager.Instance.ContinueFromPrefs();
        });
        if (buttonExit != null) buttonExit.onClick.AddListener(GlobalSceneManager.Instance.exitGame);

        List<Button> buttons = new List<Button> { buttonStart, buttonContinue, buttonExit, buttonConfig, buttonBack };
        foreach (var btn in buttons)
        {
            btn.onClick.AddListener(() => AudioManager.Instance.PlaySound("UI_Click"));
        }


        maxScoreText.gameObject.SetActive(false);
        deathCountText.gameObject.SetActive(false);
        buttonContinue.gameObject.SetActive(false);
        buttonStart.gameObject.SetActive(false);
        buttonConfig.gameObject.SetActive(false);
        buttonExit.gameObject.SetActive(false);
        buttonBack.gameObject.SetActive(false);
        controlsPanel.SetActive(false);
        optionsPanel.SetActive(false);
        StartCoroutine(ShadersJoke());
    }

    private void getVolumeSettingsFromPrefsAndApply()
    {
        float masterVolume = PlayerPrefs.GetFloat("masterVolume", 1.0f);
        float musicVolume = PlayerPrefs.GetFloat("musicVolume", 1.0f);
        float fxVolume = PlayerPrefs.GetFloat("fxVolume", 1.0f);

        AudioManager.Instance.SetMasterVolume(masterVolume);
        AudioManager.Instance.SetMusicVolume(musicVolume);
        AudioManager.Instance.SetFXVolume(fxVolume);

        if (sliderMasterVolume != null) sliderMasterVolume.value = masterVolume;
        if (sliderMusicVolume != null) sliderMusicVolume.value = musicVolume;
        if (sliderFXVolume != null) sliderFXVolume.value = fxVolume;
    }
    public void ShowControls()
    {
        if (!PlayerPrefs.HasKey("seenControls"))
        {
            PlayerPrefs.SetInt("seenControls", 1);
        }
        Debug.Log("Show Controls clicked");
        logo.SetActive(false);
        buttonContinue.gameObject.SetActive(false);
        buttonStart.gameObject.SetActive(false);
        buttonConfig.gameObject.SetActive(false);
        buttonExit.gameObject.SetActive(false);
        buttonBack.gameObject.SetActive(true);
        controlsPanel.SetActive(true);
        optionsPanel.SetActive(true);
        deathCountText.gameObject.SetActive(false);
        maxScoreText.gameObject.SetActive(false);
        notPlayedBeforeWarning.SetActive(false);
        if (PlayerPrefs.HasKey("deathCount") && PlayerPrefs.GetInt("deathCount") > 5)
        {
            cheats.SetActive(true);
        }
        else
        {
            cheats.SetActive(false);
        }
    }
    public void ShowStartScreen()
    {
        Debug.Log("Go Back clicked");
        logo.SetActive(true);
        buttonContinue.gameObject.SetActive(PlayerPrefs.HasKey("currentLevel"));
        buttonStart.gameObject.SetActive(true);
        buttonConfig.gameObject.SetActive(true);
        buttonExit.gameObject.SetActive(true);
        buttonBack.gameObject.SetActive(false);
        controlsPanel.SetActive(false);
        optionsPanel.SetActive(false);
        notPlayedBeforeWarning.SetActive(false);
        if (PlayerPrefs.HasKey("maxScore"))
        {
            int maxScore = PlayerPrefs.GetInt("maxScore");
            maxScoreText.text = "Puntaje Máximo: " + maxScore.ToString();
            maxScoreText.gameObject.SetActive(true);
        }
        else {
            maxScoreText.gameObject.SetActive(false);
        }
        if (PlayerPrefs.HasKey("deathCount"))
        {
            int deathCount = PlayerPrefs.GetInt("deathCount");
            deathCountText.text = "Muertes: " + deathCount.ToString();
            deathCountText.gameObject.SetActive(true);
        }
        else {
            deathCountText.gameObject.SetActive(false);
        }
    }
    public void OnVolumeSliderChanged(float value)
    {
        AudioManager.Instance.SetMasterVolume(value);
        PlayerPrefs.SetFloat("masterVolume", value);
    }
    public void OnMusicVolumeSliderChanged(float value)
    {
        AudioManager.Instance.SetMusicVolume(value);
        PlayerPrefs.SetFloat("musicVolume", value);
    }
    public void OnFXVolumeSliderChanged(float value)
    {
        AudioManager.Instance.SetFXVolume(value);
        PlayerPrefs.SetFloat("fxVolume", value);
    }

    private IEnumerator ShadersJoke()
    {
        StartCoroutine(StopAnimationIfKeyPressed());
        loadingText.gameObject.SetActive(true);
        shadersText.gameObject.SetActive(true);
        clickToStartText.gameObject.SetActive(false);
        yield return new WaitForSeconds(1f);
        if (skipLoading) 
        {
            HideLoadingShowMenu();
            yield break;
        };
        loadingText.text = "Cargando.";
        shadersText.text = "Compilando shaders 52/57368";
        yield return new WaitForSeconds(1.5f);
        if (skipLoading) 
        {
            HideLoadingShowMenu();
            yield break;
        };
        loadingText.text = "Cargando..";
        shadersText.text = "Compilando shaders 213/57368";
        yield return new WaitForSeconds(1.5f);
        if (skipLoading) 
        {
            HideLoadingShowMenu();
            yield break;
        };
        loadingText.text = "Cargando...";
        shadersText.text = "Compilando shaders 718/57368";
        yield return new WaitForSeconds(1.5f);
        if (skipLoading) 
        {
            HideLoadingShowMenu();
            yield break;
        };
        loadingText.text = "Cargando.";
        shadersText.text = "Compilando shaders 2045/57368";
        yield return new WaitForSeconds(1.5f);
        loadingText.gameObject.SetActive(false);
        shadersText.gameObject.SetActive(false);
        clickToStartText.gameObject.SetActive(true);
        yield return new WaitUntil(() => skipLoading);
        HideLoadingShowMenu();
    }
    public IEnumerator StopAnimationIfKeyPressed()
    {
        while (!skipLoading)
        {
            if (Input.anyKeyDown) // only escape key to skip
            {
                skipLoading = true;
                yield break;
            }
            yield return null;
        }
        skipLoading = false;
        Debug.Log("Stopped listening for key press.");
    }

    private void HideLoadingShowMenu()
    {
        loadingText.gameObject.SetActive(false);
        shadersText.gameObject.SetActive(false);
        clickToStartText.gameObject.SetActive(false);
        ShowStartScreen();
        
    }
}