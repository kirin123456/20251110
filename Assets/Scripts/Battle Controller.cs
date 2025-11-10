using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BattleController : MonoBehaviour
{
    public static BattleController instance;

    private void Awake()
    {
        instance = this;
    }

    public int startingMana = 4, maxMana = 12;
    public int playerMana, enemyMana;
    private int currentPlayerMaxMana, currentEnemyMaxMana;

    public int startingCardsAmount = 5;
    public int cardsToDrawPerTurn = 2;

    public enum TurnOrder { playerActive, playerCardAttacks, enemyActive, enemyCardAttacts }
    public TurnOrder currentPhase;

    public Transform discardPoint;

    public int playerHealth, enemyHealth;
    public bool battleEnded;
    public float resultScreenDelyTime = 1f;

    [Range(0f, 1f)]
    public float playerFirstChance = .5f;

    private bool isBossBattle = false;

    void Start()
    {
        // ✅ 현재 씬이 BossBattle이면 실제 전투 씬(Battle 1~3)으로 전환
        string currentScene = SceneManager.GetActiveScene().name;
        if (currentScene == "BossBattle")
        {
            string randomBattleScene = "Battle " + Random.Range(1, 4);
            Debug.Log($"[BossBattle] {randomBattleScene} 로 이동 중...");
            PlayerPrefs.SetInt("IsBossFight", 1); // 보스 전투 표시
            SceneManager.LoadScene(randomBattleScene);
            return; // 보스씬에서는 여기서 종료
        }

        // ✅ 실제 전투씬(Battle 1~3) 초기화
        currentPlayerMaxMana = startingMana;
        FillPlayerManan();

        DeckController.instance.DrawMultipleCards(startingCardsAmount);
        UIController.instance.SetPlayerHealthText(playerHealth);

        // ✅ 보스 전투 여부 확인
        if (PlayerPrefs.HasKey("IsBossFight"))
        {
            isBossBattle = PlayerPrefs.GetInt("IsBossFight") == 1;
            PlayerPrefs.DeleteKey("IsBossFight");
        }

        // ✅ 보스라면 체력 100으로 고정
        if (isBossBattle)
        {
            enemyHealth = 100;
            Debug.Log("[BattleController] 보스 전투 감지됨 → 체력 100으로 설정");
        }

        UIController.instance.SetEnemyHealthText(enemyHealth);

        currentEnemyMaxMana = startingMana;
        FillEnemyManan();

        if (Random.value > playerFirstChance)
        {
            currentPhase = TurnOrder.playerCardAttacks;
            AdvanceTurn();
        }

        // ✅ 사운드 null 방지
        if (AudioManager.instansce != null)
            AudioManager.instansce.PlayBGM();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.T))
        {
            AdvanceTurn();
        }
    }

    public void SpendPlayerMana(int amountToSpend)
    {
        playerMana -= amountToSpend;
        if (playerMana < 0) playerMana = 0;
        UIController.instance.SetPlayerManaText(playerMana);
    }

    public void FillPlayerManan()
    {
        playerMana = currentPlayerMaxMana;
        UIController.instance.SetPlayerManaText(playerMana);
    }

    public void SpendEnemyMana(int amountToSpend)
    {
        enemyMana -= amountToSpend;
        if (enemyMana < 0) enemyMana = 0;
        UIController.instance.SetEnemyManaText(enemyMana);
    }

    public void FillEnemyManan()
    {
        enemyMana = currentEnemyMaxMana;
        UIController.instance.SetEnemyManaText(enemyMana);
    }

    public void AdvanceTurn()
    {
        if (battleEnded) return;

        currentPhase++;

        if ((int)currentPhase >= System.Enum.GetValues(typeof(TurnOrder)).Length)
        {
            currentPhase = 0;
        }

        switch (currentPhase)
        {
            case TurnOrder.playerActive:
                UIController.instance.endTurnButton.SetActive(true);
                UIController.instance.drawCardButton.SetActive(true);

                if (currentPlayerMaxMana < maxMana)
                    currentPlayerMaxMana++;

                FillPlayerManan();
                DeckController.instance.DrawMultipleCards(cardsToDrawPerTurn);
                break;

            case TurnOrder.playerCardAttacks:
                CardPointsController.instance.PlayerAttack();
                break;

            case TurnOrder.enemyActive:
                if (currentEnemyMaxMana < maxMana)
                    currentEnemyMaxMana++;

                FillEnemyManan();

                // ✅ 기존 EnemyController 그대로 사용
                if (EnemyController.instance != null)
                    EnemyController.instance.StartAction();
                else
                    Debug.LogWarning("[BattleController] EnemyController가 존재하지 않음!");

                break;

            case TurnOrder.enemyCardAttacts:
                CardPointsController.instance.EnemyAttack();
                break;
        }
    }

    public void EndPlayerTurn()
    {
        UIController.instance.endTurnButton.SetActive(false);
        UIController.instance.drawCardButton.SetActive(false);
        AdvanceTurn();
    }

    public void DamagePlayer(int damageAmount)
    {
        if (playerHealth > 0 || !battleEnded)
        {
            playerHealth -= damageAmount;
            if (playerHealth <= 0)
            {
                playerHealth = 0;
                EndBattle();
            }

            UIController.instance.SetPlayerHealthText(playerHealth);
            UIDamageindicator damageClone = Instantiate(UIController.instance.playerDamage, UIController.instance.playerDamage.transform.parent);
            damageClone.damageText.text = damageAmount.ToString();
            damageClone.gameObject.SetActive(true);

            if (AudioManager.instansce != null)
                AudioManager.instansce.PlaySFX(6);
        }
    }

    public void DamageEnemy(int damageAmount)
    {
        if (enemyHealth > 0 || !battleEnded)
        {
            enemyHealth -= damageAmount;
            if (enemyHealth <= 0)
            {
                enemyHealth = 0;
                EndBattle();
            }

            UIController.instance.SetEnemyHealthText(enemyHealth);
            UIDamageindicator damageClone = Instantiate(UIController.instance.enemyDamage, UIController.instance.enemyDamage.transform.parent);
            damageClone.damageText.text = damageAmount.ToString();
            damageClone.gameObject.SetActive(true);

            if (AudioManager.instansce != null)
                AudioManager.instansce.PlaySFX(5);
        }
    }

    void EndBattle()
    {
        battleEnded = true;
        HandController.instance.EmptyHand();

        if (enemyHealth <= 0)
        {
            UIController.instance.battleResultText.text = isBossBattle ? "BOSS DEFEATED!" : "YOU WON!";
            foreach (CardPlacePoint point in CardPointsController.instance.enemyCardPoints)
            {
                if (point.activeCard != null)
                    point.activeCard.MoveToPoint(discardPoint.position, point.activeCard.transform.rotation);
            }
        }
        else
        {
            UIController.instance.battleResultText.text = "YOU LOSE!";
            foreach (CardPlacePoint point in CardPointsController.instance.playerCardPoints)
            {
                if (point.activeCard != null)
                    point.activeCard.MoveToPoint(discardPoint.position, point.activeCard.transform.rotation);
            }
        }

        StartCoroutine(ShowResultCo());
    }

    IEnumerator ShowResultCo()
    {
        yield return new WaitForSeconds(resultScreenDelyTime);

        if (UIController.instance != null && UIController.instance.battleEndScreen != null)
            UIController.instance.battleEndScreen.SetActive(true);
        Debug.Log("[BattleController] 결과창 표시 완료. 플레이어 입력 대기 중...");


        if (GameManager.instance != null)
        {
            GameManager.instance.AdvanceFloor();
            SceneManager.LoadScene(GameManager.instance.IsRunFinished() ? "MainMenu" : "MapScene");
        }
        else
        {
            Debug.LogWarning("[BattleController] GameManager.instance가 null 상태");
            SceneManager.LoadScene("MainMenu");
        }
    }

    public void OnBattleResultConfirm()
    {
        if (playerHealth > 0)
        {
            // 🏆 승리: 보스가 아니면 다음 층으로 이동
            if (GameManager.instance != null)
            {
                GameManager.instance.AdvanceFloor();

                if (isBossBattle || GameManager.instance.IsRunFinished())
                {
                    GameManager.instance.InitializeNewRun(); // 다음 새 게임 준비
                    SceneManager.LoadScene("MainMenu");
                }
                else
                {
                    SceneManager.LoadScene("MapScene");
                }
            }
        }
        else
        {
            // 💀 패배: MainMenu로 돌아가며 맵 초기화
            if (GameManager.instance != null)
                GameManager.instance.InitializeNewRun();

            SceneManager.LoadScene("MainMenu");
        }
    }
}
