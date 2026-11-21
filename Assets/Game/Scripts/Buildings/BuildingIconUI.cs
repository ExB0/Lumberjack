
using UnityEngine;
using UnityEngine.UI;
using Buildings;

[RequireComponent(typeof(RawImage))]
public class BuildingIconUI : MonoBehaviour
{
    [SerializeField] private Camera _renderCamera;

    private RawImage _rawImage;
    private UpgradableBuilding _building;

    private void Awake()
    {
        _rawImage = GetComponent<RawImage>();

        _renderCamera.fieldOfView = _building.GetFOV();

        Vector3 position = _renderCamera.transform.localPosition;
        position.y = _building.GetPositionY();

        _renderCamera.transform.localPosition = position;

        _renderCamera.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        if (_building == null || !_building.IsReady)
            return;

        _renderCamera.gameObject.SetActive(true);

        //_renderCamera.fieldOfView = _building.CalculateFitFOV(_renderCamera);
        _renderCamera.fieldOfView = _building.GetFOV();

        Vector3 position = _renderCamera.transform.localPosition;
        position.y = _building.GetPositionY();

        _renderCamera.transform.localPosition = position;

        RenderIcon();

        _rawImage.texture = _renderCamera.targetTexture;

        _renderCamera.gameObject.SetActive(false);
    }

    public void SetUpgradableBuilding(UpgradableBuilding upgradableBuilding)
    {
        _building = upgradableBuilding;

        if (_building == null)
            return;

        if (_renderCamera.TryGetComponent(out ParentInstaller parentInstaller))
        {
            if (parentInstaller.Parent != null &&
                _building.transform.parent != parentInstaller.Parent)
            {
                _building.transform.SetParent(parentInstaller.Parent);
            }
        }
    }

    private void RenderIcon()
    {
        RenderTexture target = _renderCamera.targetTexture;

        if (target == null)
            return;
        
        RenderTexture previous = RenderTexture.active;

        RenderTexture.active = target;

        GL.Clear(true, true, _renderCamera.backgroundColor);

        RenderTexture.active = previous;

        _renderCamera.Render();
    }
}
