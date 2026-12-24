using UnityEngine;
using UnityEngine.UI;

/// <summary>Shows the hero's hope as a bar that slides softly to its new length.</summary>
public class HopeBar : MonoBehaviour
{
    [SerializeField] private Hope hope;

    [Tooltip("An Image of type Filled. Its fill amount is the hope")]
    [SerializeField] private Image fill;

    [Tooltip("How fast the bar slides, in bar lengths per second")]
    [SerializeField] private float slideSpeed = 0.6f;

    private void Update()
    {
        fill.fillAmount = Mathf.MoveTowards(fill.fillAmount, hope.Part, slideSpeed * Time.deltaTime);
    }
}
