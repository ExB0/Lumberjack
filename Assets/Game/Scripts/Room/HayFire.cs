using System.Collections;
using UnityEngine;
using YG;
using Levels;
using Movement;

public class HayFire : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Ссылка на скрипт точки (LevelObjectiveTarget)")]
    [SerializeField] private LevelObjectiveTarget _objectiveTarget;

    [Tooltip("Объект с нормальным сеном (родитель Hay)")]
    [SerializeField] private GameObject _normalHay;

    [Tooltip("Объект со сгоревшим сеном (Burnt Hay)")]
    [SerializeField] private GameObject _burntHay;
    [SerializeField] private WaypointWalker _npcWalker;

    [Header("Settings")]
    [Tooltip("Сколько секунд горит сено перед тем, как превратиться в пепел")]
    [SerializeField] private float _burnDuration = 3f;

    private ParticleSystem[] _fireParticles;
    private bool _isBurning = false;
    private Coroutine _burnCoroutine;

    private void Awake()
    {
        if (_normalHay != null)
        {
            _fireParticles = _normalHay.GetComponentsInChildren<ParticleSystem>(true);
        }
    }

    private void Start()
    {
        if (YG2.saves.IsHayBurned)
        {
            SetBurnedState();
        }
        else
        {
            SetNormalState();
        }
    }

    private void OnEnable()
    {
        if (_objectiveTarget != null)
        {
            _objectiveTarget.Reached += OnTargetReached;
        }
    }

    private void OnDisable()
    {
        if (_objectiveTarget != null)
        {
            _objectiveTarget.Reached -= OnTargetReached;
        }
    }

    private void OnTargetReached()
    {
        if (YG2.saves.CanBurnHay && !_isBurning && !YG2.saves.IsHayBurned)
        {
            _burnCoroutine = StartCoroutine(BurnRoutine());
        }
    }

    private IEnumerator BurnRoutine()
    {
        _isBurning = true;

        // 1. Включаем огонь
        if (_fireParticles != null)
        {
            foreach (var ps in _fireParticles)
            {
                ps.gameObject.SetActive(true);
                ps.Play();
            }
        }

        // 2. Отправляем NPC к последней точке смотреть на пожар
        if (_npcWalker != null)
        {
            _npcWalker.GoToLastPointAndTalk();
        }

        // 3. Ждем, пока сено горит
        yield return new WaitForSeconds(_burnDuration);

        // 4. Сохраняем прогресс и меняем визуал
        YG2.saves.IsHayBurned = true;
        YG2.SaveProgress();
        SetBurnedState();

        // 5. Отправляем NPC обратно на маршрут
        if (_npcWalker != null)
        {
            _npcWalker.ReturnToPatrol();
        }

        _isBurning = false;
        _burnCoroutine = null;
    }

    private void SetNormalState()
    {
        if (_normalHay != null) _normalHay.SetActive(true);
        if (_burntHay != null) _burntHay.SetActive(false);

        if (_fireParticles != null)
        {
            foreach (var ps in _fireParticles)
            {
                ps.Stop();
                ps.gameObject.SetActive(false);
            }
        }
    }

    private void SetBurnedState()
    {
        if (_normalHay != null) _normalHay.SetActive(false);
        if (_burntHay != null) _burntHay.SetActive(true);

        if (_fireParticles != null)
        {
            foreach (var ps in _fireParticles)
            {
                ps.Stop();
                ps.gameObject.SetActive(false);
            }
        }

        _objectiveTarget.gameObject.SetActive(false);
    }

    [ContextMenu("Reset Hay (For Testing)")]
    public void ResetHay()
    {
        if (_burnCoroutine != null)
        {
            StopCoroutine(_burnCoroutine);
            _burnCoroutine = null;
        }

        _isBurning = false;

        YG2.saves.IsHayBurned = false;
        YG2.saves.CanBurnHay = true;
        YG2.SaveProgress();

        SetNormalState();

        if (_objectiveTarget != null && !_objectiveTarget.gameObject.activeSelf)
        {
            _objectiveTarget.gameObject.SetActive(true);
        }

        Debug.Log("<color=green>Сено успешно сброшено для тестирования!</color>");
    }
}