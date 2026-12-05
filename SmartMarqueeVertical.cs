using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SnowyLib
{
    public class VerticalSmartMarquee : MonoBehaviour
    {
        RectTransform _transform = null!;
        RectTransform _parent = null!;

        [SerializeField] float stopTime = 1f;
        [SerializeField] float duration = 2f;

        [SerializeField] bool snapStart;

        [SerializeField] bool invertDirection;

        Coroutine? routine;

        void Awake()
        {
            _transform = GetComponent<RectTransform>();
            _parent = transform.parent.GetComponent<RectTransform>();

            if (GetComponentInParent<RectMask2D>() == null)
                _parent.gameObject.AddComponent<RectMask2D>();

            GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        void Update()
        {
            if (_parent.rect.height < _transform.rect.height)
            {
                if (routine != null)
                    return;

                _transform.anchoredPosition = new Vector2(_transform.anchoredPosition.x, invertDirection ? (_transform.rect.height - _parent.rect.height)/* / 2f*/ : 0);
                routine = StartCoroutine(DoAnimation());
            }
            else if (routine != null)
            {
                StopCoroutine(routine);
                routine = null;
                _transform.localPosition = Vector3.zero;
            }
        }

        IEnumerator DoAnimation()
        {
            // Wait X seconds
            yield return new WaitForSeconds(stopTime);

            float t = 0;

            float distance = _transform.rect.height - _parent.rect.height;

            Vector3 step = (invertDirection ? Vector3.down : Vector3.up) * distance / duration;

            // Move for Y seconds
            while (t < duration)
            {
                t += Time.deltaTime;

                _transform.localPosition += step * Time.deltaTime;

                yield return null;
            }

            // Wait for X seconds
            yield return new WaitForSeconds(stopTime);

            if (!snapStart)
            {
                // Move back for Y seconds
                while (t > 0)
                {
                    t -= Time.deltaTime;

                    _transform.localPosition -= step * Time.deltaTime;

                    yield return null;
                }
            }

            routine = null;
        }
    }
}