using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using static SnowyLib.Plugin;

namespace SnowyLib
{
    public class SmartMarquee : MonoBehaviour
    {
        RectTransform _transform = null!, _parent = null!;

        [SerializeField] float _stoppedTime = 1f, _movingTime = 2f;

        [SerializeField] bool snapRight;

        Coroutine? _currentAnim;

        void Awake()
        {
            var rectMask = GetComponentInParent<RectMask2D>();

            if (rectMask == null)
            {
                logger.LogError($"{nameof(VerticalSmartMarquee)} requires a RectMask2D on a parent GameObject!");
                enabled = false;
                return;
            }

            _transform = GetComponent<RectTransform>();
            _parent = transform.parent.GetComponent<RectTransform>();
        }

        void Update()
        {
            if (_parent.rect.width < _transform.rect.width)
            {
                if (_currentAnim != null)
                    return;

                _transform.anchoredPosition = new Vector2(_transform.sizeDelta.x / 2, _transform.anchoredPosition.y);
                _currentAnim = StartCoroutine(DoAnimation());
            }
            else if (_currentAnim != null)
            {
                StopCoroutine(_currentAnim);
                _currentAnim = null;
                _transform.localPosition = Vector3.zero;
            }
        }

        IEnumerator DoAnimation()
        {
            // wait X seconds
            yield return new WaitForSeconds(_stoppedTime);

            float t = 0;
            Vector3 step = Vector3.left * (_transform.rect.width - _parent.rect.width) / _movingTime;

            // move left for Y seconds
            while (t < _movingTime)
            {
                t += Time.deltaTime;

                _transform.localPosition += step * Time.deltaTime;
                yield return null;
            }

            // wait for X seconds
            yield return new WaitForSeconds(_stoppedTime);

            if (!snapRight)
            {
                // move right for Y seconds
                while (t > 0)
                {
                    t -= Time.deltaTime;

                    _transform.localPosition -= step * Time.deltaTime;
                    yield return null;
                }
            }

            _currentAnim = null;
        }
    }
}