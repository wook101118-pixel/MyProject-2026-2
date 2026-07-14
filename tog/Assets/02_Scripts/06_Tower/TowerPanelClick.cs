using UnityEngine;
using UnityEngine.EventSystems;

namespace _02_Scripts._06_Tower
{
    public class TowerPanelClick : MonoBehaviour
    { 
        private TowerSelectionManager selectionManager;
        [SerializeField] private TowerWeapon towerWeapon;

        public TowerWeapon TowerWeapon => towerWeapon;

        private void Awake()
        {
            if (towerWeapon == null)
            {
                towerWeapon = GetComponent<TowerWeapon>();
            }
        }

        public void Initialize(TowerSelectionManager manager, TowerWeapon weapon)
        {
            selectionManager = manager;
            towerWeapon = weapon;
        }

        private void OnMouseDown()
        {
            if (IsPointerOverUI() || selectionManager == null || towerWeapon == null)
            {
                return;
            }

            selectionManager.TrySelectFromPointer(Input.mousePosition);
        }

        private bool IsPointerOverUI()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }
    }
}
