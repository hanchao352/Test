using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using DG.Tweening;

/*
录屏路径：`Assets/Q2/CandyCrush.MP4`

请仔细观察根目录中提供的知名消除游戏 Candy Crush 录屏中，选关界面对话框 Play 按钮的动画效果，请复刻这一效果，使用代码实现或者 Animation 均可，动画包括：
1. 按钮出现
2. 按钮按下
3. 按钮弹起
*/

public class Q2 : MonoBehaviour
{
    [SerializeField]
    private Button button = null;

    private RectTransform btnTransform;
    private Image btnImage;
    private Color originalColor;
    private Tweener breathTween;
    private JsonButtonHandler jsonButtonHandler;

    private void Awake()
    {
        btnTransform = button.GetComponent<RectTransform>();
        btnImage = button.GetComponent<Image>();
        originalColor = btnImage.color;

        // 给 PlayButton 添加指针事件监听
        jsonButtonHandler = button.gameObject.AddComponent<JsonButtonHandler>();
        jsonButtonHandler.Init(this);
    }

    public void OnShowBtnClick()
    {
        // 停止所有正在播放的动画
        btnTransform.DOKill();
        btnImage.DOKill();

        // 初始状态：缩小到0、颜色恢复
        btnTransform.localScale = Vector3.zero;
        btnTransform.localRotation = Quaternion.identity;
        btnImage.color = originalColor;

        // 弹性缩放出现 + Z轴晃动同时进行
        Sequence showSeq = DOTween.Sequence();
        showSeq.Append(
            btnTransform.DOScale(Vector3.one, 0.5f).SetEase(Ease.OutBack, 3f)
        );
        // 晃动与缩放同时开始
        Sequence shakeSeq = DOTween.Sequence();
        shakeSeq.Append(btnTransform.DORotate(new Vector3(0, 0, 8f), 0.15f, RotateMode.Fast));
        shakeSeq.Append(btnTransform.DORotate(new Vector3(0, 0, -6f), 0.15f, RotateMode.Fast));
        shakeSeq.Append(btnTransform.DORotate(new Vector3(0, 0, 4f), 0.12f, RotateMode.Fast));
        shakeSeq.Append(btnTransform.DORotate(new Vector3(0, 0, -2f), 0.12f, RotateMode.Fast));
        shakeSeq.Append(btnTransform.DORotate(Vector3.zero, 0.1f, RotateMode.Fast));
        showSeq.Join(shakeSeq);
        // 晃动结束后进入呼吸动画
        showSeq.OnComplete(() => StartBreathAnim());
    }

    public void OnTouchDownBtnClick()
    {
        // 停止呼吸动画
        StopBreathAnim();
        btnTransform.DOKill();
        btnImage.DOKill();

        // 按下：缩小 + 降低透明度
        btnTransform.DOScale(Vector3.one * 0.85f, 0.1f).SetEase(Ease.OutQuad);
        Color pressedColor = new Color(originalColor.r, originalColor.g, originalColor.b, 0.8f);
        btnImage.DOColor(pressedColor, 0.1f);
    }

    public void OnTouchUpBtnClick()
    {
        btnTransform.DOKill();
        btnImage.DOKill();

        // 松开：弹性放大再恢复原大小
        Sequence upSeq = DOTween.Sequence();
        upSeq.Append(
            btnTransform.DOScale(Vector3.one * 1.15f, 0.15f).SetEase(Ease.OutQuad)
        );
        upSeq.Append(
            btnTransform.DOScale(Vector3.one, 0.2f).SetEase(Ease.OutBack)
        );
        // 颜色恢复
        upSeq.Join(
            btnImage.DOColor(originalColor, 0.15f)
        );
        // 弹起结束后恢复呼吸动画
        upSeq.OnComplete(() => StartBreathAnim());
    }

    private void StartBreathAnim()
    {
        StopBreathAnim();
        // 呼吸动画：缓慢在 0.95~1.05 之间循环缩放
        breathTween = btnTransform.DOScale(Vector3.one * 1.05f, 0.8f)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .From(Vector3.one * 0.95f);
    }

    private void StopBreathAnim()
    {
        if (breathTween != null && breathTween.IsActive())
        {
            breathTween.Kill();
            breathTween = null;
        }
    }
}

// 挂在 PlayButton 上，监听指针按下/抬起事件
public class JsonButtonHandler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    private Q2 q2;

    public void Init(Q2 owner)
    {
        q2 = owner;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        q2.OnTouchDownBtnClick();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        q2.OnTouchUpBtnClick();
    }
}
