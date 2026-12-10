using DG.Tweening;
using JetBrains.Annotations;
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

public class BossHandler : EnemyController
{
    [SerializeField] private CircleCollider2D _collider;
    private float _timer;
    private bool _timerFinished = false;
    private AttackState _currentAttackState;
    private BossPhase _currentBossPhase;

    private int _bossAttackCount = 0;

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
        Nothing = 0,
        Jump = 4,
        Throw = 2,
        Wave = 3,
        CloseRange = 1,
        // dash is non existant, we can use for a different boss
        //Dash = 3,
    }

    private Dictionary<AttackState, Action> AttackStateStartFunc;

    enum BossPhase
    {
        MaxHP = 1000,
        HalfHP = 500,
        LastFight = 200,
    }

    public void SetHealth(float value)
    {
        _health -= value;
    }

    public void Awake()
    {
        base.Awake();
        //Start up
        _healthSlider.value = _maxHealth;

        AttackStateStartFunc = new Dictionary<AttackState, Action>{
    { AttackState.Jump, () =>
        {
            _currentAttackState = AttackState.Jump;
            _spriteRenderer.sprite = _spriteWhileJumping;
            _spriteRenderer.color = new Color(_spriteRenderer.color.r, _spriteRenderer.color.g, _spriteRenderer.color.b, 0.0f);
            _healthCanvas.enabled = false;
            _collider.enabled = false;
            _collider.isTrigger = true;
            _timer = 5.0f;
        }
    },
    { AttackState.Throw, () =>
        {
            _currentAttackState = AttackState.Throw;
            _timer = 1.0f;
        }
    },
    { AttackState.Wave, () =>
        {
            _currentAttackState = AttackState.Wave;
            _timer = 1.0f;
            _wave.SetActive(true);
        }
    },
    { AttackState.CloseRange, () =>
        {
            _currentAttackState = AttackState.CloseRange;
            _timer = 1.0f;
        }
    },
    //{ AttackState.Dash, () =>
    //    {
    //        _currentAttackState = AttackState.Dash;
    //        _timer = 2.0f;
    //    }
    //},
};

        // main awake
        _currentAttackState = AttackState.Nothing;
        _currentBossPhase = BossPhase.MaxHP;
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
    
    protected void Update()
    {
        base.Update();

        if (died || _targetAttacking == null) { return; }
       
        MainController mainController = _targetAttacking.GetComponent<MainController>();
        if (!mainController) { return; }
        else { _mController = mainController; }
        DisableAll();
        float radius = _wave.transform.localScale.x * 0.5f;
        float distSq = Vector3.SqrMagnitude(_wave.transform.position - _targetAttacking.transform.position);

        if (_health <= (float)BossPhase.HalfHP)
        {
            _currentBossPhase = BossPhase.HalfHP;
        }
        if (_health <= (float)BossPhase.LastFight)
        {
            _currentBossPhase = BossPhase.LastFight;
        }

        switch (_currentAttackState)
        {
            case AttackState.Jump:
                Jump();
                break;
            case AttackState.Wave:
                WaveAttack();

                if (distSq < radius * radius)
                {
                    if (!_mController.CoolDown) { _mController.TakeDamage(15); }
                }
                break;
            case AttackState.CloseRange:
                CloseRange();
                if (distSq < radius * radius)
                {
                    if (!_mController.IsTakingDamage)
                    {
                        if (_mController is PlayerMovement_S playerM)
                        {
                            playerM.Stunned(15, 2);
                        }
                        else
                        {
                            _mController.TakeDamage(15);
                        }
                    }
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
                    if (_areaInsideSwords.OverlapPoint(_targetAttacking.transform.position))
                    {
                        if (!_mController.IsTakingDamage)
                        {
                            if (_mController is PlayerMovement_S playerM)
                            {
                                playerM.Stunned(15, 2);
                            }
                            else
                            {
                                _mController.TakeDamage(15);
                            }
                        }
                    }
                }
                for (int i = 0; i < _attackCount; i++)
                {
                    // switch with collsion2d
                    if (Vector3.SqrMagnitude(_throwSwords[i].transform.position - _targetAttacking.transform.position) < 0.01f)
                    {
                        if (!_mController.IsTakingDamage)
                        {
                            if (_mController is PlayerMovement_S playerM)
                            {
                                playerM.Stunned(15, 2);
                            }
                            else
                            {
                                _mController.TakeDamage(15);
                            }
                        }
                    }
                    //_throwSwords[i].GetComponent<CollideAttack>().enabled = true;
                }
                break;
            //case AttackState.Dash:
            //    {
            //        DashAttack();
            //        if (Vector3.SqrMagnitude(transform.position - _targetAttacking.transform.position) < 1.5f)
            //        {
            //            if (!_mController.IsTakingDamage)
            //            {
            //                if (_mController is PlayerMovement_S playerM)
            //                {
            //                    playerM.Stunned(15, 2);
            //                }
            //                else
            //                {
            //                    _mController.TakeDamage(15);
            //                }
            //            }
            //        }
            //        break;
            //    }
            case AttackState.Nothing:
                {
                    FindNewAttackState();
                    break;
                }

        }
    }

    private void FindNewAttackState()
    {
        if (_targetAttacking == null) { return; }
        if (_timer <= 0.0f)
        {
            if (_currentBossPhase == BossPhase.HalfHP && _bossAttackCount <= 2)
            {
                _currentAttackState = AttackState.Wave;
                _bossAttackCount++;
                return;
            }
            else if (_currentBossPhase == BossPhase.LastFight && _bossAttackCount <= 4)
            {
                //_currentAttackState = AttackState.Dash;
                _bossAttackCount++;
                return;
            }
            if (Vector3.SqrMagnitude(_targetAttacking.transform.position - transform.position) < 30.0f)
            {
                _currentAttackState = AttackState.CloseRange;
                _timer = 1.0f;
            }
            else
            {
                int randAtkState = UnityEngine.Random.Range(2, Enum.GetNames(typeof(AttackState)).Length);
                if (System.Enum.IsDefined(typeof(AttackState), randAtkState))
                {
                    _currentAttackState = (AttackState)randAtkState;
                    AttackStateStartFunc[(AttackState)randAtkState]();
                }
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
                    if (Vector3.SqrMagnitude(transform.position - _targetAttacking.transform.position) < 0.01f)
                    {
                        Debug.Log("Player damaged");
                    }
                    _spriteRenderer.sprite = _originalSprite;
                    _spriteRenderer.color = new Color(255f, 255f, 255f, 255f);
                    _healthCanvas.enabled = true;
                    _collider.enabled = true;
                    _currentAttackState = AttackState.Nothing;
                    _timerFinished = false;
                    _timer = 2.0f;
                    _collider.isTrigger = false;
                    break;
                }
            case AttackState.Wave:
                {
                    _currentAttackState = AttackState.Nothing;
                    _timerFinished = false;
                    _attackCount = 0;
                    _timer = 2.0f;
                    break;
                }
            case AttackState.CloseRange:
                {
                    _wave.transform.localScale = _spriteRenderer.transform.parent.localScale;
                    _health -= 100;
                    _currentAttackState = AttackState.Nothing;
                    _timerFinished = false;
                    _attackCount = 0;
                    _timer = 2.0f;
                    break;
                }
            //case AttackState.Dash:
            //    {
            //        _currentAttackState = AttackState.Nothing;
            //        _timerFinished = false;
            //        _attackCount = 0;
            //        _timer = 2.0f;
            //        _collider.isTrigger = false;
            //        break;
            //    }
            case AttackState.Throw:
                {
                    _currentAttackState = AttackState.Nothing;
                    _timerFinished = false;
                    _attackCount = 0;
                    _points.Clear();
                    _lr.positionCount = 0;
                    for (int i = 0; i < _throwSwords.Count; i++)
                    {
                        _throwSwords[i].transform.position = transform.position;
                    }
                    _timer = 2.0f;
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
                    _spriteRenderer.color.g - (Time.deltaTime * 0.8f),
                    _spriteRenderer.color.b - (Time.deltaTime * 0.8f),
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
            Vector3 randomPos = _targetAttacking.transform.position + new Vector3(UnityEngine.Random.Range(-_radiusOfTarget, _radiusOfTarget), UnityEngine.Random.Range(-_radiusOfTarget, _radiusOfTarget), 0);
            if (_attackCount == 2)
            {
                randomPos = Vector3.Lerp(_targetAttacking.transform.position, transform.position, UnityEngine.Random.Range(0f, 0.5f));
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

    private void WaveAttack()
    {
        if (_timerFinished) { return; }
        if (_attackCount >= 5 && _currentBossPhase == BossPhase.HalfHP)
        {
            StartCoroutine(Wait(0.1f));
            _timerFinished = true;
        }
        else if (_attackCount >= 3 && _currentBossPhase != BossPhase.HalfHP)
        {
            StartCoroutine(Wait(2.0f));
            _timerFinished = true;
        }
        if (_timer <= 0.0f)
        {
            if (!_isScaling)
            {
                _isScaling = true;
                float speedOfWave = _currentBossPhase == BossPhase.HalfHP ? 0.3f : 0.5f;
                _wave.transform.DOScale(new Vector3(_waveRadius.transform.localScale.x, _waveRadius.transform.localScale.y, _wave.transform.localScale.z), speedOfWave).OnComplete(() =>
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

    //private void DashAttack()
    //{
    //    if (_timerFinished) { return; }
    //    if (_timer <= 0.0f)
    //    {
    //        float lerpTime = _currentBossPhase == BossPhase.LastFight ? 0.5f : 0.75f;
    //        _timerFinished = true;
    //        _spriteRenderer.color = _spriteOrgColor;
    //        _collider.isTrigger = true;
    //        gameObject.transform.DOMove(new Vector3(_targetAttacking.transform.localPosition.x, _targetAttacking.transform.localPosition.y, _targetAttacking.transform.localPosition.z), lerpTime).OnComplete(() =>
    //        {
    //            _collider.isTrigger = false;
    //            StartCoroutine(Wait(lerpTime));
    //        });
    //    }
    //    else
    //    {
    //        _timer -= Time.deltaTime;
    //    }
    //    if (_spriteRenderer.color.g > 0)
    //    {
    //        UnityEngine.Color color = new UnityEngine.Color(
    //                _spriteRenderer.color.r,
    //                _spriteRenderer.color.g - (Time.deltaTime * 0.8f),
    //                _spriteRenderer.color.b - (Time.deltaTime * 0.8f),
    //                _spriteRenderer.color.a
    //              );
    //        _spriteRenderer.color = color;
    //    }
    //}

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
            Vector2 newPos = Vector3.MoveTowards(transform.position, _targetAttacking.transform.position, _followPlayerSpeed * Time.deltaTime);
            transform.position = newPos;
            //StartCoroutine(Wait(0.5f));
            _timer -= Time.deltaTime;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (_mController == null) { return; }
        PlayerMovement_S collisionMovement = collision.GetComponent<PlayerMovement_S>();
        if (collisionMovement && !_mController.CoolDown)
        {
            collisionMovement.TakeDamage(15);
        }
    }

    IEnumerator Wait(float time)
    {
        yield return new WaitForSeconds(time);
        AttackFinish();
    }

    IEnumerator Die(float time, GameObject gameObject)
    {
        yield return new WaitForSeconds(time);
        Destroy(gameObject);
    }

    protected override void Died()
    {
        died = true;
        StartCoroutine(Die(3f, gameObject));
    }
}
