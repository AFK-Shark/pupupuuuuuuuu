using System.Threading;
using UnityEngine;
using UnityEngine.UI;

public sealed class AsyncSpriteView : MonoBehaviour
{
    [SerializeField] private AssetReferenceDescriptor spriteReference;
    [SerializeField] private Image targetImage;

    private CancellationTokenSource _cts;
    private AssetHandle<Sprite> _spriteHandle;

    private async void OnEnable()
    {
        if (spriteReference == null || targetImage == null || AssetManager.Instance == null)
            return;

        _cts = new CancellationTokenSource();

        AssetLoadResult<AssetHandle<Sprite>> result =
            await AssetManager.Instance.LoadAsync<Sprite>(
                spriteReference.Key,
                _cts.Token,
                nameof(AsyncSpriteView));

        if (!result.Success)
        {
            Debug.LogError($"Sprite load failed: {result.Error} | {result.Message}");
            return;
        }

        _spriteHandle = result.Value;
        targetImage.sprite = _spriteHandle.Asset;
    }

    private void OnDisable()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;

        _spriteHandle?.Release();
        _spriteHandle = null;

        if (targetImage != null)
            targetImage.sprite = null;
    }
}