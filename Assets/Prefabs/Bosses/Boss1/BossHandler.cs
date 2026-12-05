using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using TMPro;
using TMPro.EditorUtilities;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;
using static UnityEditor.Experimental.GraphView.GraphView;
using static UnityEngine.GraphicsBuffer;

public class BossHandler : MonoBehaviour
{
    [SerializeField] private CircleCollider2D _collider;
    [SerializeField] private GameObject _playerAttacking;
    private PlayerMovement_S _playerM;
    private float _timer;
    private bool _timerFinished = false;
    private AttackState _currentAttackState;

    [Header("Health")]
    [SerializeField] private float _bossHP;
    [SerializeField] private float _bossMaxHP;
    [SerializeField] private Slider _healthSlider;
    [SerializeField] private TMP_Text _healthDisplay;
    [SerializeField] private Canvas _healthCanvas;

    [Header("Jump Attack")]
    [SerializeField] private Sprite _spriteWhileJumping;
    [SerializeField] private Sprite _originalSprite;
    [SerializeField] private SpriteRenderer _spriteRenderer;
    [SerializeField] private Color _spriteOrgColor;
    [SerializeField] private float _followPlayerSpeed = 0.1f;

    [Header("Charge Attack")]
    [SerializeField] private GameObject _wave;
    [SerializeField] private Transform _waveRadius;
    private int _attackCount = 0;
    private bool _isScaling = false;

    [Header("Close Range Attack")]
    [SerializeField] private Transform _closeAttackRadius;

    [Header("Thorw Attack")]
    [SerializeField] private List<GameObject> _throwSwords;
    private List<bool> _throwSwordCanDamage;
    [SerializeField] private PolygonCollider2D _areaInsideSwords;
    List<Vector2> _points = new List<Vector2>();
    [SerializeField] LineRenderer _lr;
    private int _swordCount = 0;
    private bool _swordThrowComplete = false;
    private float _radiusOfTarget = 3f;

    enum AttackState
    {
        Nothing,
        Jump,
        Throw,
        Charge,
        CloseRange,
        Dash,
    }

    enum BossPhase
    {
        MaxHP = 100,
        HalfHP = 50,
        LastFight = 20,
    }

    public void SetHealth(float value)
    {
        _bossHP -= value;
    }

    public void Awake()
    {
        //Start up
        _healthSlider.value = _bossMaxHP;
        _playerM = _playerAttacking.GetComponent<PlayerMovement_S>();

        // test Jump Attack
        //_currentAttackState = AttackState.JumpAttack;
        //_spriteRenderer.sprite = _spriteWhileJumping;
        //_spriteRenderer.color = new Color(_spriteRenderer.color.r, _spriteRenderer.color.g, _spriteRenderer.color.b, 0.0f);
        //_healthCanvas.enabled = false;
        //_collider.enabled = false;
        //_timer = 5.0f;

        // test Charge Attack
        //_currentAttackState = AttackState.ChargeAttack;
        //_timer = 1.0f;
        //_wave.SetActive(true);

        // test Throw Attack
        //_currentAttackState = AttackState.Throw;
        //_timer = 1.0f;

        // test Close Range Attack
        //_currentAttackState = AttackState.CloseRange;
        //_timer = 1.0f;

        // test Dash Attack
        //_currentAttackState = AttackState.Dash;
        //_timer = 2.0f;

        // main awake
        _currentAttackState = AttackState.Nothing;
        FindNewAttackState();
        _timer = 2.0f;
    }

    public void DisableAll()
    {
        foreach (GameObject sword in _throwSwords)
        {
            sword.GetComponent<CollideAttack>().enabled = false;
        }
    }

    public void Update()
    {
        DisableAll();
        if (_bossHP <= 0)
        {
            Debug.Log("PlayerDeathAnimation()");
        }
        float radius = _wave.transform.localScale.x * 0.5f;
        float distSq = Vector3.SqrMagnitude(_wave.transform.position - _playerAttacking.transform.position);

        switch (_currentAttackState)
        {
            case AttackState.Jump:
                Jump();
                break;
            case AttackState.Charge:
                ChargeAttack();

                if (distSq < radius * radius)
                {
                    Debug.Log("Player taking poison damage");
                    _playerM.Stunned(15, 2);
                }
                break;
            case AttackState.CloseRange:
                CloseRange();
                if (distSq < radius * radius)
                {
                    Debug.Log("Player taking poison damage");
                    _playerM.Stunned(15, 2);
                }
                break;
            case AttackState.Throw:
                ThrowAttack();
                if (_points.Count != 0)
                {
                    _lr.positionCount = _points.Count + 1;

                    for (int i = 0; i < _points.Count; i++)
                    {
                        _lr.SetPosition(i, _points[i]);
                    }

                    _lr.SetPosition(_points.Count, _points[0]);
                    if (_areaInsideSwords.OverlapPoint(_playerAttacking.transform.position))
                    {
                        if (!_playerM.IsTakingDamage)
                        {
                            _playerM.Stunned(15, 2);
                        }
                    }
                }
                for (int i = 0; i < _attackCount; i++)
                {
                    // switch with collsion2d
                    if (Vector3.SqrMagnitude(_throwSwords[i].transform.position - _playerAttacking.transform.position) < 0.01f)
                    {
                        _playerM.Stunned(15, 2);
                    }
                    //_throwSwords[i].GetComponent<CollideAttack>().enabled = true;
                }
                break;
            case AttackState.Dash:
                {
                    DashAttack();
                    if (Vector3.SqrMagnitude(transform.position - _playerAttacking.transform.position) < 1.5f)
                    {
                        _playerM.Stunned(15, 2);
                    }
                    break;
                }
            case AttackState.Nothing:
                {
                    FindNewAttackState();
                    break;
                }

        }
        _healthSlider.value = _bossHP;
        _healthDisplay.text = $"{_bossHP}/{_bossMaxHP}";
    }

    private void FindNewAttackState()
    {
        if (_timer <= 0.0f)
        {
            Debug.Log("inside range");
            if (Vector3.SqrMagnitude(transform.position - _closeAttackRadius.position) < 0.5f)
            {
                _currentAttackState = AttackState.CloseRange;
                _timer = 1.0f;
            }
            else
            {
                //int randAtkState = UnityEngine.Random.Range(0, Enum.GetNames(typeof(AttackState)).Length);
            }
        }
        else
        {
            _timer -= Time.deltaTime;
        }
    }

    private void AttackFinish()
    {
        switch (_currentAttackState)
        {
            case AttackState.Jump:
                {
                    if (Vector3.SqrMagnitude(transform.position - _playerAttacking.transform.position) < 0.01f)
                    {
                        Debug.Log("Player damaged");
                    }
                    _spriteRenderer.sprite = _originalSprite;
                    _spriteRenderer.color = new Color(255f, 255f, 255f, 255f);
                    _healthCanvas.enabled = true;
                    _collider.enabled = true;
                    _currentAttackState = AttackState.Nothing;
                    _timerFinished = false;
                    break;
                }
            case AttackState.Charge:
                {
                    _currentAttackState = AttackState.Nothing;
                    _timerFinished = false;
                    _attackCount = 0;
                    break;
                }
            case AttackState.CloseRange:
                {
                    _wave.transform.localScale = _spriteRenderer.transform.parent.localScale;
                    _bossHP -= 100;
                    _currentAttackState = AttackState.Nothing;
                    _timerFinished = false;
                    _attackCount = 0;
                    _timer = 2.0f;
                    break;
                }
            case AttackState.Dash:
                {
                    _currentAttackState = AttackState.Nothing;
                    _timerFinished = false;
                    _attackCount = 0;
                    _spriteRenderer.color = _spriteOrgColor;
                    break;
                }
            case AttackState.Throw:
                {
                    _currentAttackState = AttackState.Throw;
                    _timerFinished = false;
                    _attackCount = 0;
                    _points.Clear();
                    _lr.positionCount = 0;
                    for (int i = 0; i < _throwSwords.Count; i++)
                    {
                        _throwSwords[i].transform.position = transform.position;
                    }
                    break;
                }
        }
    }

    private void CloseRange()
    {
        if (_timerFinished) { return; }
        if (_timer <= 0.0f)
        {
            float lerpTime = 0.25f;
            _timerFinished = true;
            _spriteRenderer.color = _spriteOrgColor;
            _wave.transform.DOScale(new Vector3(_closeAttackRadius.transform.localScale.x, _closeAttackRadius.transform.localScale.y, _closeAttackRadius.transform.localScale.z), lerpTime).OnComplete(() =>
            {
                StartCoroutine(Wait(lerpTime));
            });
        }
        else
        {
            _timer -= Time.deltaTime;
        }
        if (_spriteRenderer.color.g > 0)
        {
            UnityEngine.Color color = new UnityEngine.Color(
                    _spriteRenderer.color.r,
                    _spriteRenderer.color.g - (Time.deltaTime*0.8f),
                    _spriteRenderer.color.b - (Time.deltaTime*0.8f),
                    _spriteRenderer.color.a
                  );
            _spriteRenderer.color = color;
        }
    }

    private void ThrowAttack()
    {
        if (_timerFinished) { return; }
        if (_attackCount >= _throwSwords.Count)
        {
            StartCoroutine(Wait(3.0f));
            _timerFinished = true;
            for (int i = 0; i < _throwSwords.Count; i++)
            {
                _points.Add(_throwSwords[i].transform.position);
            }
            _areaInsideSwords.points = _points.ToArray();
        }
        if (_timer <= 0.0f)
        {
            Vector3 randomPos = _playerAttacking.transform.position + new Vector3(UnityEngine.Random.Range(-_radiusOfTarget, _radiusOfTarget), UnityEngine.Random.Range(-_radiusOfTarget, _radiusOfTarget), 0);
            if (_attackCount == 2)
            {
                //Vector3 dPlayerToBossX = Mathf.Abs(_playerAttacking.transform.position - transform.position);
                //Vector3 dPlayerToBossY = Mathf.Abs(_playerAttacking.transform.position - transform.position);
                randomPos = Vector3.Lerp(_playerAttacking.transform.position, transform.position, UnityEngine.Random.Range(0f, 0.5f));
            }
            _throwSwords[_attackCount].transform.DOMove(randomPos, 0.5f).OnComplete(() =>
            {
                _attackCount++;
            });
            _timer = 1.0f;
        }
        else
        {
            _timer -= Time.deltaTime;
        }
    }

    private void ChargeAttack()
    {
        if (_timerFinished) { return; }
        if (_attackCount >= 3)
        {
            StartCoroutine(Wait(2.0f));
            _timerFinished = true;
        }
        if (_timer <= 0.0f)
        {
            if (!_isScaling)
            {
                _isScaling = true;
                //ChargeAttackDelayed();
                _wave.transform.DOScale(new Vector3(_waveRadius.transform.localScale.x, _waveRadius.transform.localScale.y, _wave.transform.localScale.z), 0.5f).OnComplete(() =>
                {
                    _wave.transform.localScale = _spriteRenderer.transform.parent.localScale;
                    _timer = 1.0f;
                    _attackCount++;
                    _isScaling = false;
                });
            }
        }
        else
        {
            _timer -= Time.deltaTime;
        }
    }

    private void DashAttack()
    {
        if (_timerFinished) { return; }
        if (_timer <= 0.0f)
        {
            float lerpTime = 0.25f;
            _timerFinished = true;
            gameObject.transform.DOMove(new Vector3(_playerAttacking.transform.localPosition.x, _playerAttacking.transform.localPosition.y, _playerAttacking.transform.localPosition.z), lerpTime).OnComplete(() =>
            {
                StartCoroutine(Wait(lerpTime));
            });
        }
        else
        {
            _timer -= Time.deltaTime;
        }
        if (_spriteRenderer.color.g > 0)
        {
            UnityEngine.Color color = new UnityEngine.Color(
                    _spriteRenderer.color.r,
                    _spriteRenderer.color.g - (Time.deltaTime * 0.8f),
                    _spriteRenderer.color.b - (Time.deltaTime * 0.8f),
                    _spriteRenderer.color.a
                  );
            _spriteRenderer.color = color;
        }
    }

    private void Jump()
    {
        if (_timerFinished) { return; }
        if (_timer <= 4.0f)
        {
            Color color = _spriteRenderer.color;
            if (color.a <= 0.5)
            {
                color.a += 0.0005f;
            }
            _spriteRenderer.color = color;
        }
        if (_timer <= 0.0f)
        {
            StartCoroutine(Wait(1.0f));
            _timerFinished = true;
        }
        else
        {
            // zero delay follow player
            Vector2 newPos = Vector3.MoveTowards(transform.position, _playerAttacking.transform.position, _followPlayerSpeed * Time.deltaTime);
            transform.position = newPos;
            //StartCoroutine(Wait(0.5f));
            _timer -= Time.deltaTime;
        }
    }

    IEnumerator Wait(float time)
    {
        yield return new WaitForSeconds(time);
        AttackFinish();
    }

    IEnumerator ChargeAttackDelayed()
    {
        yield return new WaitForSeconds(0.2f);
        // create a new wave to go with this
        _wave.transform.DOScale(new Vector3(_waveRadius.transform.localScale.x, _waveRadius.transform.localScale.y, _wave.transform.localScale.z), 1f);
    }
}
