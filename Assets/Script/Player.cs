using UnityEngine;
using UnityEngine.UI;

public class Player : MonoBehaviour
{
    public enum WeaponMode
    {
        Unarmed,
        Bow,
        Sword
    }

    public enum SwordAttackType
    {
        None,
        Stab,
        Slash
    }

    [Header("Weapon")]
    public WeaponMode currentWeapon = WeaponMode.Bow;

    [Header("Components")]
    public Rigidbody2D rb;
    public Animator bodyAnimator;
    public Animator handAnimator;

    [Header("Body Reference")]
    public Transform body;

    [Header("Hand")]
    public Transform handPivot;

    [Header("Run Dust")]
    public Animator dustAnimator;
    public float dustMinSpeed = 0.8f;
    public float dustMaxSpeed = 1.5f;

    [Header("Jump Dust")]
    public Animator jumpDustAnimator;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip jumpSound;
    public AudioClip doubleJumpSound;
    public AudioClip shootArrowSound;
    public AudioSource runAudioSource;
    public AudioClip runSound;
    public AudioClip landingSound;
    public AudioClip swordStabSound;
    public AudioClip swordSlashSound;

    [Header("Bow Charge Sound")]
    public AudioSource chargeAudioSource;
    public AudioClip chargeBowSound;

    [Header("Run Sound Pitch")]
    public float runPitchMin = 0.85f;
    public float runPitchMax = 1.35f;

    [Header("Cursor")]
    public Texture2D defaultCursor;
    public Vector2 cursorHotspot;

    [Header("Movement")]
    public float walkSpeed = 5f;
    public float runSpeed = 8f;
    public float jumpHeight = 7f;

    float movement;
    bool isGround;
    bool wasGrounded;
    bool isRunning;
    bool isFiring;

    [Header("Jump")]
    public int maxJumpCount = 2;
    int jumpCount;

    [Header("Prone")]
    public bool isProne;
    public KeyCode proneKey = KeyCode.C;

    [Header("Prone Movement")]
    public float crawlSpeed = 2f;

    [Header("Collider")]
    public BoxCollider2D bodyCollider;
    public Vector2 standColliderSize;
    public Vector2 standColliderOffset;
    public Vector2 proneColliderSize;
    public Vector2 proneColliderOffset;

    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundRadius = 0.2f;
    public LayerMask whatIsGround;

    [Header("Fire")]
    public GameObject arrowPrefab;
    public float arrowSpeed = 7f;
    public Transform spawnRight;
    public Transform spawnUp;
    public Transform spawnUpRight;
    public Transform spawnDown;

    float fireDireX;
    float fireDireY;
    Vector2 lockedFireDir;

    [Header("Bow Charge")]
    public float maxChargeTime = 1.5f;
    public float maxChargeMultiplier = 2f;

    [Header("Charge UI")]
    public GameObject chargeBarFrame;
    public Image chargeBarFill;

    [Header("Unarmed")]
    bool isUnarmedAttacking;
    bool unarmedComboQueued;
    int unarmedComboIndex;

    [Header("Unarmed Throw")]
    public GameObject stonePrefab;
    public Transform throwSpawn;
    public float throwForce = 7f;

    [Header("Climb")]
    public GameObject climbPrompt;
    public float climbSpeed = 3f;
    public LayerMask ladderLayer;   // 🔥 INI WAJIB ADA

    bool isNearLadder;
    bool isClimbing;


    [Header("Sword Setting")]
    int swordAttackIndex = 0;
    bool isSwordAttacking;
    bool comboQueued;
    int maxSwordCombo = 2;
    bool isSwordMoveAttack;

    SwordAttackType currentSwordAttackType = SwordAttackType.None;

    float mouseHoldTime;
    float chargeTimer;
    float currentChargeMultiplier = 1f;
    bool isHoldingMouse;
    bool isCharging;
    bool arrowSpawnedThisShot;
    bool isThrowing;

    const float TAP_THRESHOLD = 0.2f;

    int baseLayer;
    int bowLayer;
    int swordLayer;
    int unarmedLayer;

    void Start()
    {
        baseLayer = bodyAnimator.GetLayerIndex("Base Layer");
        bowLayer = bodyAnimator.GetLayerIndex("BowBody");
        swordLayer = bodyAnimator.GetLayerIndex("Sword");
        unarmedLayer = bodyAnimator.GetLayerIndex("Unarmed");

        SetWeapon(currentWeapon);

        if (chargeBarFrame) chargeBarFrame.SetActive(false);
        if (chargeBarFill) chargeBarFill.fillAmount = 0f;
    }

    void Update()
    {
        if (!isProne)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) SetWeapon(WeaponMode.Unarmed);
            if (Input.GetKeyDown(KeyCode.Alpha2)) SetWeapon(WeaponMode.Bow);
            if (Input.GetKeyDown(KeyCode.Alpha3)) SetWeapon(WeaponMode.Sword);
        }

        HandleProne();

        movement = Input.GetAxisRaw("Horizontal");
        isRunning = Input.GetKey(KeyCode.LeftShift) && !isCharging;

        wasGrounded = isGround;
        isGround = Physics2D.OverlapCircle(groundCheck.position, groundRadius, whatIsGround);

        if (isGround && !wasGrounded && rb.velocity.y <= 0f)
        {
            jumpCount = 0;
        }

        if (Input.GetKeyDown(KeyCode.Space) && !isProne && !isCharging)
            Jump();   // ✅ PANGGIL SAJA

        bodyAnimator.SetBool("IsGround", isGround);
        bodyAnimator.SetFloat("Walk", Mathf.Abs(movement));
        bodyAnimator.SetBool("Run", isRunning && Mathf.Abs(movement) > 0.01f);

        FlipBody();
        HandleRunDust();
        HandleRunSound();

        if (currentWeapon == WeaponMode.Bow) HandleBowInput();
        if (currentWeapon == WeaponMode.Sword) HandleSwordInput();

        if (currentWeapon == WeaponMode.Unarmed)
        {
            HandleUnarmedInput();
        }

        HandleClimb();

        if (isClimbing)
        {
            return;
        }


    }

    void Jump()
    {
        if (jumpCount >= maxJumpCount) return;

        rb.velocity = new Vector2(rb.velocity.x, jumpHeight);
        jumpCount++;

        bodyAnimator.SetTrigger("Jump");

        if (audioSource)
            audioSource.PlayOneShot(
                jumpCount == 1 ? jumpSound : doubleJumpSound
            );

        if (jumpCount > 1 && jumpDustAnimator)
            jumpDustAnimator.SetTrigger("DustJump");
    }



    void SetWeapon(WeaponMode mode)
    {
        currentWeapon = mode;

        bodyAnimator.SetLayerWeight(baseLayer, 1f);
        bodyAnimator.SetLayerWeight(bowLayer, 0f);
        bodyAnimator.SetLayerWeight(swordLayer, 0f);
        bodyAnimator.SetLayerWeight(unarmedLayer, 0f);

        if (mode == WeaponMode.Unarmed)
        {
            bodyAnimator.SetLayerWeight(unarmedLayer, 1f);
            bodyAnimator.SetBool("IsSwordMode", false);
        }
        else if (mode == WeaponMode.Bow)
        {
            bodyAnimator.SetLayerWeight(bowLayer, 1f);
            bodyAnimator.SetBool("IsSwordMode", false);
        }
        else if (mode == WeaponMode.Sword)
        {
            bodyAnimator.SetLayerWeight(swordLayer, 1f);
            bodyAnimator.SetBool("IsSwordMode", true);
        }

        handAnimator.gameObject.SetActive(mode == WeaponMode.Bow);

        // reset state aman
        isFiring = false;
        isCharging = false;
        isHoldingMouse = false;
        isSwordAttacking = false;
        bodyAnimator.SetBool("IsAttacking", false);
    }   

    // ================UNARMED======================

    void HandleUnarmedInput()
    {
        // ❌ BLOKIR TOTAL JIKA BUKAN UNARMED
        if (currentWeapon != WeaponMode.Unarmed) return;

        // ===== THROW PUNYA PRIORITAS =====
        if (Input.GetKeyDown(KeyCode.V))
        {
            if (isUnarmedAttacking) return;

            isUnarmedAttacking = true;
            bodyAnimator.SetBool("IsAttacking", true);
           
            bodyAnimator.SetTrigger("Throw");
            return;
        }

        // ===== ATTACK =====
        if (Input.GetMouseButtonDown(0))
        {
            if (!isUnarmedAttacking)
            {
                isUnarmedAttacking = true;
                unarmedComboQueued = false;
                unarmedComboIndex = 0;

                bodyAnimator.SetInteger("UnarmedComboIndex", unarmedComboIndex);
                bodyAnimator.SetBool("IsAttacking", true);
                bodyAnimator.ResetTrigger("Throw"); // 🔥 PENTING
              
            }
            else
            {
                unarmedComboQueued = true;
            }
        }
    }


    public void SpawnStone()
    {
        GameObject stone = Instantiate(
            stonePrefab,
            throwSpawn.position,
            Quaternion.identity
        );

        Rigidbody2D rbStone = stone.GetComponent<Rigidbody2D>();
        if (rbStone == null) return;

        Collider2D stoneCol = stone.GetComponent<Collider2D>();
        if (stoneCol && bodyCollider)
        {
            Physics2D.IgnoreCollision(stoneCol, bodyCollider);
        }

        float dir = Mathf.Sign(body.localScale.x);
        rbStone.velocity = new Vector2(dir * throwForce, 2.5f);
    }



public void EndUnarmedAttack()
    {
        if (unarmedComboQueued)
        {
            unarmedComboQueued = false;
            unarmedComboIndex = 1;

            bodyAnimator.SetInteger("UnarmedComboIndex", unarmedComboIndex);
            
        }
        else
        {
            ResetUnarmedState();
        }
    }

    public void EndThrow()
    {
        ResetUnarmedState();
    }

    void ResetUnarmedState()
    {
        isUnarmedAttacking = false;
        unarmedComboQueued = false;
        unarmedComboIndex = 0;

        bodyAnimator.SetBool("IsAttacking", false);
    }

    // ====================UNARMED==============================

    // ================== SWORD ==================

    void HandleSwordInput()
    {
        if (Input.GetMouseButtonDown(0))
        {
            if (!isGround)
            {
                currentSwordAttackType = SwordAttackType.Slash;
                isSwordMoveAttack = true;
                bodyAnimator.SetBool("IsAttacking", true);
                return;
            }

            if (isProne)
            {
                currentSwordAttackType = SwordAttackType.Stab;
                isSwordMoveAttack = false;
                bodyAnimator.SetBool("IsAttacking", true);
                return;
            }

            if (!isSwordAttacking)
            {
                isSwordAttacking = true;
                comboQueued = false;

                isSwordMoveAttack = Mathf.Abs(movement) > 0.05f;

                currentSwordAttackType =
                    swordAttackIndex == 0
                    ? SwordAttackType.Slash
                    : SwordAttackType.Stab;

                bodyAnimator.SetInteger("SwordAttackIndex", swordAttackIndex);
                bodyAnimator.SetBool("IsAttacking", true);
            }
            else
            {
                comboQueued = true;
            }
        }
    }

    public void EndSwordAttack()
    {
        bodyAnimator.SetBool("IsAttacking", false);

        swordAttackIndex = 1 - swordAttackIndex;

        if (comboQueued)
        {
            comboQueued = false;

            // ✅ SATU-SATUNYA FIX AUDIO COMBO
            currentSwordAttackType =
                swordAttackIndex == 0
                ? SwordAttackType.Slash
                : SwordAttackType.Stab;

            bodyAnimator.SetInteger("SwordAttackIndex", swordAttackIndex);
            bodyAnimator.SetBool("IsAttacking", true);
        }
        else
        {
            isSwordAttacking = false;
            isSwordMoveAttack = false;
            currentSwordAttackType = SwordAttackType.None;
        }
    }

    public void PlaySwordAttackSound()
    {
        if (!audioSource) return;

        switch (currentSwordAttackType)
        {
            case SwordAttackType.Slash:
                if (swordSlashSound)
                    audioSource.PlayOneShot(swordSlashSound);
                break;

            case SwordAttackType.Stab:
                if (swordStabSound)
                    audioSource.PlayOneShot(swordStabSound);
                break;
        }
    }

    // ================== SWORD ==================






// ===================== BOW ========================
void HandleBowInput()
        {
            if (Input.GetMouseButtonDown(0) && !isFiring && !isProne)
            {
                mouseHoldTime = 0f;
                isHoldingMouse = true;
                isCharging = false;

                HandleFireDirection();
                lockedFireDir = new Vector2(fireDireX, fireDireY); // 🔒 KUNCI ARAH TAP

                bodyAnimator.SetBool("IsAttacking", true);

                if (chargeAudioSource && chargeBowSound)
                {
                    chargeAudioSource.clip = chargeBowSound;
                    chargeAudioSource.Play();
                }
            }

            if (Input.GetMouseButton(0) && isHoldingMouse)
            {
                mouseHoldTime += Time.deltaTime;

                // ===== TAP → BELUM CHARGE =====
                if (!isCharging && mouseHoldTime < TAP_THRESHOLD)
                {
                    // kunci arah untuk tembakan biasa
                    fireDireX = lockedFireDir.x;
                    fireDireY = lockedFireDir.y;
                }

                // ===== MASUK MODE CHARGE =====
                if (!isCharging && mouseHoldTime >= TAP_THRESHOLD)
                {
                    isCharging = true;
                    chargeTimer = 0f;

                    handAnimator.SetBool("IsCharging", true);
                    handAnimator.speed = 0.15f;

                    if (chargeBarFrame)
                        chargeBarFrame.SetActive(true);
                }


                HandleFireDirection();
                FaceCursor();

                // 🔥 ARAH UNTUK ANIMASI (REALTIME)
                handAnimator.SetFloat("FireDireX", Mathf.Abs(fireDireX));
                handAnimator.SetFloat("FireDireY", -fireDireY);
            }

            if (isCharging)
            {
                chargeTimer += Time.deltaTime;
                float t = Mathf.Clamp01(chargeTimer / maxChargeTime);
                currentChargeMultiplier = Mathf.Lerp(1f, maxChargeMultiplier, t);
                handAnimator.speed = Mathf.Lerp(0.15f, 1f, t);

                if (chargeBarFill) chargeBarFill.fillAmount = t;
            }

            if (Input.GetMouseButtonUp(0) && isHoldingMouse)
            {
                isHoldingMouse = false;

                // 🔥 BEDAKAN TAP vs CHARGE
                if (!isCharging)
                {
                    // ✅ TAP SHOT → PAKAI ARAH TERKUNCI
                    fireDireX = lockedFireDir.x;
                    fireDireY = lockedFireDir.y;
                }
                // else: charge pakai arah realtime (sudah benar)

                // 🔥 KIRIM ARAH FINAL KE ANIMATOR
                handAnimator.SetFloat("FireDireX", Mathf.Abs(fireDireX));
                handAnimator.SetFloat("FireDireY", fireDireY);


                handAnimator.SetBool("IsCharging", false);
                handAnimator.speed = 1f;
                handAnimator.SetTrigger("Fire");

                if (chargeAudioSource && chargeAudioSource.isPlaying)
                    chargeAudioSource.Stop();

                isFiring = true;
                isCharging = false;

                if (chargeBarFrame) chargeBarFrame.SetActive(false);
                if (chargeBarFill) chargeBarFill.fillAmount = 0f;
            }
        }

    // ==================================================

    public void FireArrow()
    {
        if (arrowSpawnedThisShot) return; // 🔒 ANTI DOBEL
        arrowSpawnedThisShot = true;

        Transform spawn;
        float absX = Mathf.Abs(fireDireX);

        if (fireDireY > 0.35f && absX > 0.35f)
            spawn = spawnUpRight;
        else if (fireDireY > 0.35f)
            spawn = spawnUp;
        else if (fireDireY < -0.35f)
            spawn = spawnDown;
        else
            spawn = spawnRight;

        Vector2 dir = new Vector2(fireDireX, fireDireY).normalized;

        GameObject arrow = Instantiate(
            arrowPrefab,
            spawn.position,
            Quaternion.identity
        );

        Rigidbody2D rbArrow = arrow.GetComponent<Rigidbody2D>();
        rbArrow.velocity = dir * arrowSpeed * currentChargeMultiplier;

        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        arrow.transform.rotation = Quaternion.Euler(0, 0, angle);

        if (audioSource && shootArrowSound)
            audioSource.PlayOneShot(shootArrowSound);

        currentChargeMultiplier = 1f;
    }



    public void EndFire()
    {
        isFiring = false;
        arrowSpawnedThisShot = false; // 🔥 PENTING
        bodyAnimator.SetBool("IsAttacking", false);
        handAnimator.Play("Hand_Idle", 0, 0f);
    }


    void HandleFireDirection()
        {
            Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            mouseWorld.z = 0;
            Vector2 dir = (mouseWorld - handPivot.position).normalized;
            fireDireX = dir.x;
            fireDireY = dir.y;
        }

        void FlipBody()
        {
            if (movement == 0) return;
            body.localScale = new Vector3(movement < 0 ? -1 : 1, 1, 1);
        }

        void FaceCursor()
        {
            body.localScale = new Vector3(fireDireX < 0 ? -1 : 1, 1, 1);
        }

    void HandleClimb()
    {
        // Cek apakah dekat ladder
        Collider2D ladder = Physics2D.OverlapCircle(
            transform.position,
            0.5f,
            ladderLayer
        );

        isNearLadder = ladder != null &&
                       currentWeapon == WeaponMode.Unarmed;

        // Tampilkan prompt
        if (climbPrompt)
            climbPrompt.SetActive(isNearLadder && !isClimbing);

        // Tekan F untuk masuk / keluar climb
        if (isNearLadder && Input.GetKeyDown(KeyCode.F))
        {
            isClimbing = !isClimbing;

            rb.gravityScale = isClimbing ? 0 : 1;
            rb.velocity = Vector2.zero;
        }

        // Saat climbing
        if (isClimbing)
        {
            float vertical = Input.GetAxisRaw("Vertical");
            rb.velocity = new Vector2(0, vertical * climbSpeed);

            bodyAnimator.SetFloat("Walk", Mathf.Abs(vertical));
            bodyAnimator.SetBool("IsGround", true);
        }
    }


    void FixedUpdate()
    {
        if (isClimbing)
        {
            return; // 🔥 STOP SEMUA MOVEMENT SAAT CLIMB
        }

        float speed;

        if (isProne)
            speed = crawlSpeed;
        else if (isRunning)
            speed = runSpeed;
        else
            speed = walkSpeed;

        rb.velocity = new Vector2(movement * speed, rb.velocity.y);
    }

    void HandleRunDust()
        {
            if (!dustAnimator) return;

            float speedAbs = Mathf.Abs(rb.velocity.x) / runSpeed;
            speedAbs = Mathf.Clamp01(speedAbs);

            bool shouldMoveDust =
                isGround &&
                speedAbs > 0.05f &&
                !isProne &&
                (
                    !isSwordAttacking ||     // jalan / lari normal
                    isSwordMoveAttack        // 🔥 attack sambil gerak
                );

            dustAnimator.SetBool("IsMove", shouldMoveDust);

            float targetSpeed = Mathf.Lerp(
                dustMinSpeed,
                dustMaxSpeed,
                speedAbs
            );

            dustAnimator.speed = shouldMoveDust ? targetSpeed : 1f;
        }




        void HandleRunSound()
        {
            if (!runAudioSource || !runSound) return;

            float speedAbs = Mathf.Abs(rb.velocity.x) / runSpeed;
            speedAbs = Mathf.Clamp01(speedAbs);

            // 🔥 SUARA SELALU ADA SELAMA GERAK & DI TANAH
            bool shouldPlay =
                isGround &&
                speedAbs > 0.05f;

            if (!shouldPlay)
            {
                if (runAudioSource.isPlaying)
                    runAudioSource.Stop();
                return;
            }

            if (!runAudioSource.isPlaying)
            {
                runAudioSource.clip = runSound;
                runAudioSource.loop = true;
                runAudioSource.Play();
            }

            if (isProne)
            {
                // 🐢 PRONE → SUARA ADA & LEBIH TERASA
                runAudioSource.pitch = Mathf.Lerp(0.6f, 0.8f, speedAbs);
                runAudioSource.volume = 0.6f;   // 🔥 DIBESARKAN
            }
            else
            {
                // 🚶 JALAN / 🏃 LARI (TERMASUK SAAT MENYERANG)
                runAudioSource.pitch = Mathf.Lerp(runPitchMin, runPitchMax, speedAbs);
                runAudioSource.volume = 1f;
            }
        }

    void HandleProne()
        {
            if (Input.GetKeyDown(proneKey))
            {
                isProne = !isProne;
                bodyAnimator.SetBool("IsProne", isProne);
                UpdateCollider();
            }
        }

        void UpdateCollider()
        {
            bodyCollider.size = isProne ? proneColliderSize : standColliderSize;
            bodyCollider.offset = isProne ? proneColliderOffset : standColliderOffset;
        }
    }
