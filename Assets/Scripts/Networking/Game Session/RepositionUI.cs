using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public enum RepositionContext
{
    Stuck,
    Death
}

public class RepositionUI : Panel
{
    [SerializeField] private CanvasGroup repositionCanvasGroup;
    private Coroutine canvasFadeCoroutine;
    public bool isFading => canvasFadeCoroutine != null;
    public float fadeDuration;
    public float fadeHoldTime = 0.5F;

    public UnityAction OnStartFade;
    public UnityAction OnMidFade;
    public UnityAction OnEndFade;
    
    
    public void RepositionPlayer(Pose pose, RepositionContext context)
    {
        if (canvasFadeCoroutine == null)
        {
            if (context == RepositionContext.Stuck)
            {
                OnStartFade += () =>
                {
                    VehicleController.Instance.stuckManager.stuckTime = 0;
                    VehicleController.Instance.defence.Disable();
                    VehicleController.Instance.WeaponController.Disable();
                };

                OnMidFade += () =>
                {
                    VehicleController.Instance.ResetAndReposition(pose);
                    VehicleController.Instance.PauseMenuEnable();
                    VehicleController.Instance.defence.Enable();
                };
            }
            else if ( context == RepositionContext.Death)
            {
                OnMidFade += () =>
                {
                    // Revert camera colour
                    VehicleController.Instance.cameraController.ResetDeathTint();
                    VehicleController.Instance.ResetAndReposition(pose);
                    VehicleController.Instance.Revive();
                };
            }

            StartCoroutine(RepositionPlayerRoutine());
        }
    }
    
    private IEnumerator RepositionPlayerRoutine()
    {
        repositionCanvasGroup.gameObject.SetActive(true);
        OnStartFade?.Invoke();
        canvasFadeCoroutine = StartCoroutine(FadeCanvas(fadeDuration, 1F));

        yield return canvasFadeCoroutine;
        
        yield return new WaitForSeconds(fadeHoldTime);
        OnMidFade?.Invoke();
        
        canvasFadeCoroutine = StartCoroutine(FadeCanvas(fadeDuration, 0F));
        yield return new WaitUntil(() => canvasFadeCoroutine == null);
        OnEndFade?.Invoke();
        repositionCanvasGroup.gameObject.SetActive(false);

        OnStartFade = null;
        OnMidFade = null;
        OnEndFade = null;
    }
    
    private IEnumerator FadeCanvas(float duration, float targetAlpha)
    {
        float startAlpha = repositionCanvasGroup.alpha;
        float rate = 1F / duration;
        float progress = 0F;
        // Debug.Log($"Fade: {startAlpha}, {targetAlpha}");

        while (progress < 1F)
        {
            repositionCanvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, progress);
            progress += rate * Time.deltaTime;
            yield return null;
        }
        
        repositionCanvasGroup.alpha = targetAlpha;
        canvasFadeCoroutine = null;
    }
}
