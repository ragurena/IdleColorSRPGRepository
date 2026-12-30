using UnityEngine;
using UnityEngine.UI;

// 章バナーの左をグレーにし、スチル左端の切れ目をグラデーションで隠す。
public sealed class StoryBannerFade : MonoBehaviour
{
    const float FadeIntoStill = 0.45f;

    RectTransform _plate;
    RectTransform _art;
    Image _fade;
    float _aspect = 1.5f;
    float _bannerWidth;
    float _artWidth;
    Texture2D _texture;
    Sprite _sprite;

    public void Bind(RectTransform plate, RectTransform art, Image fade, float aspect)
    {
        _plate = plate;
        _art = art;
        _fade = fade;
        _aspect = aspect > 0.1f ? aspect : 1.5f;
        Stretch();
        Apply();
    }

    void LateUpdate()
    {
        Apply();
    }

    void OnDestroy()
    {
        if (_sprite != null)
            Destroy(_sprite);
        if (_texture != null)
            Destroy(_texture);
    }

    void Stretch()
    {
        if (_fade == null)
            return;
        RectTransform rect = _fade.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        _fade.type = Image.Type.Simple;
        _fade.preserveAspect = false;
        _fade.color = Color.white;
    }

    void Apply()
    {
        if (_plate == null || _art == null || _fade == null)
            return;
        Canvas.ForceUpdateCanvases();
        float bannerWidth = _plate.rect.width;
        float bannerHeight = _plate.rect.height;
        float artWidth = _art.rect.width;
        if (artWidth <= 1f && bannerHeight > 1f)
            artWidth = bannerHeight * _aspect;
        if (bannerWidth <= 1f || artWidth <= 1f)
            return;
        if (_sprite != null && Mathf.Abs(bannerWidth - _bannerWidth) < 0.5f && Mathf.Abs(artWidth - _artWidth) < 0.5f)
            return;
        _bannerWidth = bannerWidth;
        _artWidth = artWidth;
        Build(bannerWidth, artWidth);
    }

    void Build(float bannerWidth, float artWidth)
    {
        int width = Mathf.Clamp(Mathf.RoundToInt(bannerWidth), 64, 1024);
        const int height = 8;
        if (_texture == null || _texture.width != width)
        {
            if (_sprite != null)
                Destroy(_sprite);
            if (_texture != null)
                Destroy(_texture);
            _texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            _texture.wrapMode = TextureWrapMode.Clamp;
            _texture.filterMode = FilterMode.Bilinear;
            _sprite = Sprite.Create(_texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        float stillLeft = bannerWidth - artWidth;
        if (stillLeft < 0f)
            stillLeft = 0f;
        float fadeEnd = stillLeft + artWidth * FadeIntoStill;
        if (fadeEnd <= stillLeft)
            fadeEnd = stillLeft + 1f;
        Color black = new Color(0.02f, 0.02f, 0.025f, 1f);
        Color dark = new Color(0.10f, 0.10f, 0.12f, 1f);
        for (int x = 0; x < width; x++)
        {
            float px = (x + 0.5f) / width * bannerWidth;
            Color pixel;
            if (px <= stillLeft)
            {
                float t = stillLeft > 1f ? px / stillLeft : 1f;
                pixel = Color.Lerp(black, dark, Smoother(t));
                pixel.a = 1f;
            }
            else if (px >= fadeEnd)
            {
                pixel = dark;
                pixel.a = 0f;
            }
            else
            {
                float t = (px - stillLeft) / (fadeEnd - stillLeft);
                pixel = dark;
                pixel.a = 1f - Smoother(t);
            }
            for (int y = 0; y < height; y++)
                _texture.SetPixel(x, y, pixel);
        }
        _texture.Apply(false, false);
        _fade.sprite = _sprite;
        _fade.color = Color.white;
        Stretch();
    }

    static float Smoother(float t)
    {
        if (t <= 0f)
            return 0f;
        if (t >= 1f)
            return 1f;
        return t * t * t * (t * (t * 6f - 15f) + 10f);
    }
}
