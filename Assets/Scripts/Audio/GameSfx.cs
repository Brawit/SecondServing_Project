using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// เสียงประกอบทั้งเกม: ไฟล์อยู่ใน Assets/Resources/Sfx (ชื่อไฟล์ = ชื่อเสียง)
// - ไม่ต้องวางในฉาก สร้างเองตอนเริ่มเกม
// - เปลี่ยนเสียง: วางไฟล์ใหม่ทับชื่อเดิม / ไม่อยากได้เสียงไหน: ลบไฟล์นั้น เกมข้ามให้เอง
// - ฟัง event ของระบบเดิมเป็นหลัก จุดที่ไม่มี event เรียก GameSfx.Play("ชื่อ")
[DefaultExecutionOrder(1000)]
public class GameSfx : MonoBehaviour
{
    [Header("Volume")]
    [Tooltip("ความดังรวมของเสียงประกอบ (ปรับระหว่าง Play ได้)")]
    [Range(0f, 1f)] [SerializeField] private float masterVolume = 0.7f;

    [Tooltip("ความดังเสียงผัดระหว่างทำอาหารจานหลัก")]
    [Range(0f, 1f)] [SerializeField] private float sizzleVolume = 0.35f;

    private static GameSfx instance;

    private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
    private readonly List<RaycastResult> uiHits = new List<RaycastResult>();
    private readonly AudioSource[] voices = new AudioSource[8];
    private int nextVoice;
    private AudioSource sizzle;

    private PlayerWallet wallet;
    private ShopManager shop;
    private CustomerManager customers;
    private PlayerActionController actions;
    private DayEndManager dayEnd;
    private float moneySoundFrom;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        if (instance == null) new GameObject("GameSfx").AddComponent<GameSfx>();
    }

    // เล่นเสียง 1 ครั้ง / pitchRange = สุ่มเสียงสูงต่ำเล็กน้อย ฟังซ้ำแล้วไม่น่าเบื่อ
    public static void Play(string clipName, float volume = 1f, float pitchRange = 0.05f)
    {
        if (instance != null) instance.PlayClip(clipName, volume, pitchRange);
    }

    private void Awake()
    {
        instance = this;
        for (int i = 0; i < voices.Length; i++) voices[i] = MakeSource(false);
        sizzle = MakeSource(true);
    }

    private AudioSource MakeSource(bool loop)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.loop = loop;
        return source;
    }

    private void Start()
    {
        moneySoundFrom = Time.unscaledTime + 1f; // เงินที่เปลี่ยนตอนโหลดเซฟไม่ใช่การซื้อขาย

        wallet = PlayerWallet.Instance;
        shop = ShopManager.Instance;
        dayEnd = DayEndManager.Instance;
        customers = FindFirstObjectByType<CustomerManager>();
        actions = FindFirstObjectByType<PlayerActionController>();

        if (wallet != null) wallet.OnMoneyChanged += HandleMoney;
        if (shop != null)
        {
            shop.OnShopOpened += HandleShopOpened;
            shop.OnServiceTimeUp += HandleTimeUp;
        }
        if (customers != null) customers.OnCustomerServed += HandleServed;
        if (actions != null) actions.OnItemEaten += HandleEaten;
        if (dayEnd != null) dayEnd.OnDayEndStarted += HandleDayEnd;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
        if (wallet != null) wallet.OnMoneyChanged -= HandleMoney;
        if (shop != null)
        {
            shop.OnShopOpened -= HandleShopOpened;
            shop.OnServiceTimeUp -= HandleTimeUp;
        }
        if (customers != null) customers.OnCustomerServed -= HandleServed;
        if (actions != null) actions.OnItemEaten -= HandleEaten;
        if (dayEnd != null) dayEnd.OnDayEndStarted -= HandleDayEnd;
    }

    private void HandleMoney(int before, int after)
    {
        if (Time.unscaledTime < moneySoundFrom) return;
        PlayClip(after > before ? "coin" : "buy", 0.8f, 0.04f);
    }

    private void HandleShopOpened() { PlayClip("shop_open", 1f, 0f); }
    private void HandleTimeUp() { PlayClip("time_up", 0.8f, 0f); }
    private void HandleServed(Customer customer, RecipeData recipe) { PlayClip("serve", 0.9f, 0.04f); }
    private void HandleEaten(ItemData item) { PlayClip("eat", 0.9f, 0.06f); }
    private void HandleDayEnd(DayEndReason reason) { PlayClip("sleep", 0.8f, 0f); }

    private void Update()
    {
        UpdateSizzle();

        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame && IsOverButton(mouse.position.ReadValue()))
        {
            PlayClip("click", 0.6f, 0.03f);
        }
    }

    // ผัดเฉพาะจานหลัก (เครื่องดื่มกับของหวานไม่มีเสียงน้ำมัน) ค่อยๆ ดังและเบา ไม่ตัดห้วน
    private void UpdateSizzle()
    {
        CookingSession session = CookingSession.Instance;
        bool cooking = session != null && session.IsCooking && session.CurrentRecipe != null && session.CurrentRecipe.course == DishCourse.Main;
        float goal = cooking ? sizzleVolume * masterVolume : 0f;

        if (cooking && !sizzle.isPlaying)
        {
            sizzle.clip = GetClip("sizzle");
            sizzle.volume = 0f;
            if (sizzle.clip != null) sizzle.Play();
        }
        sizzle.volume = Mathf.MoveTowards(sizzle.volume, goal, Time.unscaledDeltaTime * 2f);
        if (!cooking && sizzle.isPlaying && sizzle.volume <= 0f) sizzle.Stop();
    }

    private bool IsOverButton(Vector2 screenPosition)
    {
        EventSystem system = EventSystem.current;
        if (system == null) return false;

        uiHits.Clear();
        system.RaycastAll(new PointerEventData(system) { position = screenPosition }, uiHits);
        if (uiHits.Count == 0 || uiHits[0].gameObject == null) return false;

        // เฉพาะของที่อยู่บนสุดเท่านั้น (ปุ่มที่ถูกหน้าต่างอื่นบังไม่นับ)
        Button button = uiHits[0].gameObject.GetComponentInParent<Button>();
        return button != null && button.IsInteractable();
    }

    private void PlayClip(string clipName, float volume, float pitchRange)
    {
        AudioClip clip = GetClip(clipName);
        if (clip == null) return;

        // เสียงเดียวกันซ้อนในเสี้ยววินาที (เช่น ได้ของ 3 ชิ้นพร้อมกัน) = เล่นครั้งเดียว ไม่ดังทะลุ
        if (lastPlayed.TryGetValue(clipName, out float last) && Time.unscaledTime - last < 0.05f) return;
        lastPlayed[clipName] = Time.unscaledTime;

        AudioSource voice = voices[nextVoice];
        nextVoice = (nextVoice + 1) % voices.Length;
        voice.Stop();
        voice.clip = clip;
        voice.pitch = 1f + Random.Range(-pitchRange, pitchRange);
        voice.volume = volume * masterVolume;
        voice.Play();
    }

    private AudioClip GetClip(string clipName)
    {
        if (!clips.TryGetValue(clipName, out AudioClip clip))
        {
            clip = Resources.Load<AudioClip>("Sfx/" + clipName);
            clips[clipName] = clip;
        }
        return clip;
    }
}
