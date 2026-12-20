using TMPro;
using UnityEngine;
namespace WeaveSign.UI.Learning
{
    [ExecuteAlways]
    public class MysticFeedbackHint : MonoBehaviour
    {
        public TMP_Text result;
        TMP_Text label;
        void OnEnable(){label=GetComponent<TMP_Text>();}
        void LateUpdate(){if(label!=null)label.enabled=result!=null && string.IsNullOrWhiteSpace(result.text);}
    }
}
