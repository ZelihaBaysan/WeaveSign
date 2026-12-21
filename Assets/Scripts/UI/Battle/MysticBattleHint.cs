using TMPro;
using UnityEngine;
namespace WeaveSign.UI.Battle
{
    [ExecuteAlways]
    public class MysticBattleHint : MonoBehaviour
    {
        public TMP_Text status;
        TMP_Text label;
        void OnEnable(){label=GetComponent<TMP_Text>();}
        void LateUpdate(){if(label!=null)label.enabled=status==null || !status.gameObject.activeInHierarchy || string.IsNullOrWhiteSpace(status.text);}
    }
}
