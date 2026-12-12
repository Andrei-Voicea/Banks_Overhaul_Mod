////////////////////////////////////////////////////////////////////
//Project Purpose: Enhancing the Daggerfall Unity Bank System     //
////////////////////////////////////////////////////////////////////
//Class Purpose: Main Bank Manager Which Handles All Functionality//
////////////////////////////////////////////////////////////////////
//Made by: Andrei Voicea                                          //
////////////////////////////////////////////////////////////////////


using UnityEngine;
using DaggerfallWorkshop.Game.Banking;
using DaggerfallWorkshop.Game;
using DaggerfallWorkshop.Utility;
using DaggerfallWorkshop;
using DaggerfallWorkshop.Game.Serialization;
using DaggerfallWorkshop.Game.Utility.ModSupport;
using DaggerfallWorkshop.Game.Utility.ModSupport.ModSettings;
using System;
using DaggerfallWorkshop.Game.Formulas;
using DaggerfallWorkshop.Game.Entity;
using DaggerfallConnect;
using static DaggerfallWorkshop.Game.PlayerEnterExit;
using DaggerfallWorkshop.Game.UserInterfaceWindows;
using DaggerfallWorkshop.Game.Questing;
using UnityEngine.Profiling;
using static BanksOverhaul.GlobalConfig;
using static BanksOverhaul.BankMessageHandler;
using DaggerfallWorkshop.Game.Utility;
using DaggerfallWorkshop.Game.UserInterface;
using DaggerfallWorkshop.Game.Items;


namespace BanksOverhaul
{

    [FullSerializer.fsObject("v1")]
    public class BanksRemasteredSaveData
    {

        public BankExpanded[] bankstruct = new BankExpanded[BanksRemastered.BankStructSize];
        public bool LoadedFirstTime;
        public long RegionEventsRemainedDays;
        public long LastCheckoutDate;
        public bool DepositsActive = true;
    }

    public class BanksRemastered : MonoBehaviour, IHasModSaveData
    {

        public static BanksRemastered instance;

        #region Constants

        private const long ConversionTime = DaggerfallDateTime.DaysPerYear * DaggerfallDateTime.MinutesPerDay;
        private const float MessageDelay = 6f;
        private const int GoldCap = 500000;

        #endregion

        #region Variables

        static readonly int[] loanVals = { 10000, 15000, 20000, 25000, 30000, 35000, 40000, 45000, 50000 };
        static readonly float[] BonusRateOffsetVals = { 1f, 1.05f, 1.095f, 1.15f, 1.2f, 1.25f, 1.3f, 1.35f, 1.4f, 1.45f, 1.5f };

        public static bool AutomaticDeposit { get; set; }
        public static bool RestrictLoanOption { get; set; }
        public static bool BonusRateWithStats { get; set; }

        public static bool BankQuality { get; set; }

        public static bool RegionFactors { get; set; }

        public static bool ResetDatePunish { get; set; }

        public static bool BankBan { get; set; }

        public static bool AllowDepositing { get; set; }


        private bool HasLoadedData = false;
        private bool LoadedFirstTime = false;
        private bool DepositsActive = false;

        private bool HadLOC = false;
        public static int LoanAmount { get; set; }
        public static int DepositDaysNumber { get; set; }
        public static int BankStructSize = DaggerfallUnity.Instance.ContentReader.MapFileReader.RegionCount;

        public static int PercentageLost { get; set; }

        public static int SpoilsOfWar { get; set; }
        private long DepositDaysDue;
        private long RegionEventsRemainedDays;
        private long LastCheckoutDate = DaggerfallUnity.Instance.WorldTime.DaggerfallDateTime.ToClassicDaggerfallTime() + ConversionTime;

        public static float BonusRate { get; set; }
        public static float BonusRateOffset { get; set; }

        public BankExpanded[] bankstruct = new BankExpanded[BankStructSize];

        private static PlayerEntity playerentity = GameManager.Instance.PlayerEntity;


        #endregion

        #region Mod Initialization
        static Mod mod;

        [Invoke(StateManager.StateTypes.Start, 0)]
        public static void Init(InitParams initParams)
        {
            mod = initParams.Mod;
            var go = new GameObject(mod.Title);
            go.AddComponent<BanksRemastered>();
            mod.SaveDataInterface = instance;
            FormulaHelper.RegisterOverride(mod, "CalculateMaxBankLoan", (Func<int>)CalculateMaxBankLoan);
            mod.IsReady = true;
        }

        private void LoadSettings(ModSettings modSettings, ModSettingsChange change)
        {
            Profiler.BeginSample(ProfilingTag + nameof(LoadSettings));

            try
            {

                if (change.HasChanged("DepositSettings"))
                {
                    AllowDepositing = modSettings.GetValue<bool>("DepositSettings", "AllowDepositing");
                    AutomaticDeposit = modSettings.GetValue<bool>("DepositSettings", "AllowAutomaticDepositing");
                    BonusRate = modSettings.GetValue<float>("DepositSettings", "BonusRate");
                    DepositDaysNumber = modSettings.GetValue<int>("DepositSettings", "DepositDays");
                    BankQuality = modSettings.GetValue<bool>("DepositSettings", "AllowBankQuality");
                    BonusRateWithStats = modSettings.GetValue<bool>("DepositSettings", "AllowStatsForBonus");
                    BonusRateOffset = BonusRateOffsetVals[modSettings.GetInt("DepositSettings", "BonusRateOffset")];
                    DepositDaysDue = DaggerfallDateTime.MinutesPerDay * DepositDaysNumber;

                    DaggerfallBankManager.OnDepositGold -= SetDepositTimer;
                    DaggerfallBankManager.OnDepositLOC -= SetDepositTimer;
                    DaggerfallBankManager.OnDepositGold -= AUTOSetDepositTimer;
                    DaggerfallBankManager.OnDepositLOC -= AUTOSetDepositTimer;
                    OnTransitionInterior -= HandleTransitionToInterior;
                    DaggerfallUI.UIManager.OnWindowChange -= CheckLetterOfCredit;
                    DaggerfallBankManager.OnWithdrawLOC -= LetterOfCreditWithdrawn;

                    if (AllowDepositing == true)
                    {
                        DaggerfallUI.UIManager.OnWindowChange += CheckLetterOfCredit;
                        DaggerfallBankManager.OnWithdrawLOC += LetterOfCreditWithdrawn;

                        if (AutomaticDeposit == true)
                        {
                            DaggerfallBankManager.OnDepositGold += AUTOSetDepositTimer;
                            DaggerfallBankManager.OnDepositLOC += AUTOSetDepositTimer;
                        }
                        else
                        {
                            DaggerfallBankManager.OnDepositGold += SetDepositTimer;
                            DaggerfallBankManager.OnDepositLOC += SetDepositTimer;
                        }

                        if (BankQuality == true)
                            OnTransitionInterior += HandleTransitionToInterior;
                    }
                }

                if (change.HasChanged("LoanSettings"))
                {
                    RestrictLoanOption = modSettings.GetValue<bool>("LoanSettings", "AllowLoanRestriction");
                    LoanAmount = loanVals[modSettings.GetInt("LoanSettings", "LoanMaxPerLevel")];
                }

                if (change.HasChanged("RegionEventsSettings"))
                {
                    RegionFactors = modSettings.GetValue<bool>("RegionEventsSettings", "AllowRegionFactors");
                    PercentageLost = modSettings.GetValue<int>("RegionEventsSettings", "GoldPercentageLost");
                    SpoilsOfWar = modSettings.GetValue<int>("RegionEventsSettings", "SpoilsOfWarPercentage");
                }

                if (change.HasChanged("PrisonConsequencesSettings"))
                {
                    ResetDatePunish = modSettings.GetValue<bool>("PrisonConsequencesSettings", "AllowDepositDateReset");
                    BankBan = modSettings.GetValue<bool>("PrisonConsequencesSettings", "AllowBankBanning");

                    DaggerfallCourtWindow.OnEndPrisonTime -= PunishPrison;
                    DaggerfallUI.UIManager.OnWindowChange -= PunishBanishment;

                    if (ResetDatePunish == true)
                        DaggerfallCourtWindow.OnEndPrisonTime += PunishPrison;

                    if (BankBan == true)
                    {
                        SyncBanished();
                        DaggerfallUI.UIManager.OnWindowChange += PunishBanishment;
                    }
                }

                if (change.HasChanged("DepositSettings", "AllowDepositing"))
                    SyncDepositState();
            }
            catch
            {
                Debug.LogError(ErrorMessageHandler(BankModErrors.FAILED_LOAD_SETTINGS));
            }

            Profiler.EndSample();
        }



        #endregion

        #region Unity Methods
        private void Awake()
        {
            instance = this;

        }


        private void Start()
        {
            mod.LoadSettingsCallback = LoadSettings;
            mod.LoadSettings();

            SaveLoadManager.OnStartLoad += _ =>
            {
                HasLoadedData = false;
            };

            StartGameBehaviour.OnStartGame += (_, __) =>
            {
                HasLoadedData = true;
                LoadedFirstTime = false;
                LastCheckoutDate = DaggerfallUnity.Instance.WorldTime.DaggerfallDateTime.ToClassicDaggerfallTime() + ConversionTime;
                RegionEventsRemainedDays = 0;
            };

        }

        private void Update()
        {

            if (HasLoadedData == true)
            {

                if (LoadedFirstTime == false)
                {

                    for (int i = 0; i < BankStructSize; i++)
                    {
                        bankstruct[i] = new BankExpanded();

                        if (BankBan == true)
                            SyncBanishedRegion(i);
                    }

                    LoadedFirstTime = true;
                    DepositsActive = false;
                    SyncDepositState();

                }

                if (RegionFactors == true)
                    WriteRegionFlags();

                if (AutomaticDeposit == true && AllowDepositing == true)
                {

                    AUTORewardBonusDeposit();

                }
                else if (AutomaticDeposit == false && AllowDepositing == true)
                {

                    RewardBonusDeposit();

                }

            }

        }

        #endregion

        #region LoanRestrictionMethods

        private static bool PlayerHasAnyLoan()
        {
            BankRecordData_v1[] accounts = DaggerfallBankManager.BankAccounts;

            for (int i = 0; i < BankStructSize; i++)
                if (accounts[i].loanTotal > 0)
                    return true;

            return false;
        }

        public static int CalculateMaxBankLoan()
        {
            if (RestrictLoanOption == true && PlayerHasAnyLoan() == true)
                return 0;

            return playerentity.Level * LoanAmount;
        }

        #endregion


        private void HandleTransitionToInterior(TransitionEventArgs args)
        {


            if (HasLoadedData == true && GameManager.Instance.PlayerEnterExit.BuildingType == DFLocation.BuildingTypes.Bank && PlayerActivate.IsBuildingOpen(DFLocation.BuildingTypes.Bank))
            {
                int index = GameManager.Instance.PlayerGPS.CurrentRegionIndex;
                DaggerfallUI.MessageBox(PrintBankQualityMessage(bankstruct[index].GetQualityType()), true);
            }

        }


        #region DepositState

        private void SyncDepositState()
        {
            if (HasLoadedData == false || LoadedFirstTime == false || AllowDepositing == DepositsActive)
                return;

            long CurrentDate = DaggerfallUnity.Instance.WorldTime.DaggerfallDateTime.ToClassicDaggerfallTime() + ConversionTime;

            for (int i = 0; i < BankStructSize; i++)
            {
                if (bankstruct[i] == null)
                    continue;

                bankstruct[i].ResetDeposit();
                bankstruct[i].SetBonusRewarded(false);

                if (AllowDepositing == true && DaggerfallBankManager.BankAccounts[i].accountGold > 0 && (BankBan == false || IsRegionBanished(i) == false))
                    bankstruct[i].SetBankDepositDate(CurrentDate);
            }

            DepositsActive = AllowDepositing;

        }

        #endregion

        #region NOAUTO

        private void SetDepositTimer(TransactionType type, TransactionResult result, int amount)
        {
            Profiler.BeginSample(ProfilingTag + nameof(SetDepositTimer));

            if (result == TransactionResult.NONE && IsValidDeposit(type, amount))
            {
                int index = GameManager.Instance.PlayerGPS.CurrentRegionIndex;
                long date = DaggerfallUnity.Instance.WorldTime.DaggerfallDateTime.ToClassicDaggerfallTime() + ConversionTime;

                bankstruct[index].SetBankDepositDate(date);
                bankstruct[index].SetBonusRewarded(false);



                DaggerfallUI.AddHUDText(DepositMessageHandler(DepositDaysNumber == 1 ? DepositMessageState.DEPOSIT_ONE_DAY : DepositMessageState.DEPOSIT, DepositDaysNumber), MessageDelay);


            }
            else
            {
                Debug.Log(DepositMessageHandler(DepositMessageState.FAILED_DEPOSIT));
            }

            Profiler.EndSample();

        }


        private void RewardBonusDeposit()
        {

            Profiler.BeginSample(ProfilingTag + nameof(RewardBonusDeposit));


            int index = GameManager.Instance.PlayerGPS.CurrentRegionIndex;
            long CurrentDate = DaggerfallUnity.Instance.WorldTime.DaggerfallDateTime.ToClassicDaggerfallTime() + ConversionTime;
            if (CurrentDate >= bankstruct[index].GetBankDepositDate() + DepositDaysDue && bankstruct[index].IsBonusRewarded() == false && bankstruct[index].GetBankDepositDate() != 0)
            {
                if (DaggerfallBankManager.BankAccounts[index].accountGold != 0)
                {

                    float bonusrate = CalculateBonusRate(index);
                    int BonusGold = CalculateBonusGold(index, bonusrate);

                    if (BonusGold != 0)
                    {

                        BonusGold = AddCappedGold(index, BonusGold);
                        DaggerfallUI.AddHUDText(DepositMessageHandler(DepositMessageState.REWARD, BonusGold, (int)bonusrate), MessageDelay);

                    }
                    else
                    {

                        DaggerfallUI.AddHUDText(DepositMessageHandler(DepositMessageState.ZERO_PROFIT), MessageDelay);

                    }

                }
                else
                {
                    DaggerfallUI.AddHUDText(DepositMessageHandler(DepositMessageState.MISSED_DEPOSIT), MessageDelay);
                }

                bankstruct[index].SetBonusRewarded(true);
                bankstruct[index].SetBankDepositDate(0);

            }

            Profiler.EndSample();

        }

        #endregion

        #region AUTO
        private void AUTOSetDepositTimer(TransactionType type, TransactionResult result, int amount)
        {
            Profiler.BeginSample(ProfilingTag + nameof(AUTOSetDepositTimer));

            if (result == TransactionResult.NONE && IsValidDeposit(type, amount))
            {
                int index = GameManager.Instance.PlayerGPS.CurrentRegionIndex;

                if (bankstruct[index].GetBankDepositDate() == 0)
                {
                    long date = DaggerfallUnity.Instance.WorldTime.DaggerfallDateTime.ToClassicDaggerfallTime() + ConversionTime;
                    bankstruct[index].SetRemainedDays(0);
                    bankstruct[index].SetBankDepositDate(date);
                    DaggerfallUI.AddHUDText(DepositMessageHandler(DepositDaysNumber == 1 ? DepositMessageState.DEPOSIT_ONE_DAY : DepositMessageState.DEPOSIT, DepositDaysNumber), MessageDelay);


                }

            }
            else
            {
                Debug.Log(DepositMessageHandler(DepositMessageState.FAILED_DEPOSIT));
            }

            Profiler.EndSample();

        }

        private void AUTORewardBonusDeposit()
        {

            Profiler.BeginSample(ProfilingTag + nameof(AUTORewardBonusDeposit));

            int index = GameManager.Instance.PlayerGPS.CurrentRegionIndex;

            long CurrentDate = DaggerfallUnity.Instance.WorldTime.DaggerfallDateTime.ToClassicDaggerfallTime() + ConversionTime;
            long DateRewardDeposit = bankstruct[index].GetBankDepositDate() + DepositDaysDue - bankstruct[index].GetRemainedDays();

            if (CurrentDate >= DateRewardDeposit && bankstruct[index].GetBankDepositDate() != 0)
            {

                long DaysPassedFromLastPayout = ((CurrentDate - bankstruct[index].GetBankDepositDate()) + bankstruct[index].GetRemainedDays());
                int initialGold = DaggerfallBankManager.BankAccounts[index].accountGold;

                if (initialGold == 0)
                {

                    DaggerfallUI.AddHUDText(DepositMessageHandler(DepositMessageState.MISSED_DEPOSIT), MessageDelay);

                }
                else
                {

                    float bonusrate = CalculateBonusRate(index);
                    int FinalGold = 0;
                    int BonusGold = CalculateBonusGold(index, bonusrate);

                    for (int i = 1; i <= DaysPassedFromLastPayout / DepositDaysDue && BonusGold != 0; i++)
                    {
                        if (FinalGold + BonusGold >= GoldCap)
                        {
                            AddCappedGold(index, GoldCap - FinalGold);
                            FinalGold = GoldCap;
                            break;
                        }

                        FinalGold += AddCappedGold(index, BonusGold);

                        BonusGold = CalculateBonusGold(index, bonusrate);

                    }


                    if (BonusGold != 0)
                    {
                        DaggerfallUI.AddHUDText(DepositMessageHandler(DepositMessageState.REWARD, DaggerfallBankManager.BankAccounts[index].accountGold - initialGold, (int)bonusrate), MessageDelay);
                    }
                    else
                    {
                        DaggerfallUI.AddHUDText(DepositMessageHandler(DepositMessageState.ZERO_PROFIT), MessageDelay);
                    }
                }

                bankstruct[index].SetBankDepositDate(CurrentDate);

                if (DaysPassedFromLastPayout >= DepositDaysDue)
                    bankstruct[index].SetRemainedDays(DaysPassedFromLastPayout % DepositDaysDue);
                else bankstruct[index].SetBankDepositDate(0);

            }

            Profiler.EndSample();

        }

        private float CalculateBonusRate(int index)
        {
            Profiler.BeginSample(ProfilingTag + nameof(CalculateBonusRate));

            float bonusRate = BonusRate;

            if (BankQuality == true)
            {
                if (bonusRate + (float)bankstruct[index].GetQualityType() >= 1)
                    bonusRate = bonusRate + (float)bankstruct[index].GetQualityType();
                else
                    bonusRate = 1;
            }

            if (BonusRateWithStats == true)

                bonusRate = bonusRate * (BonusRateOffset + ((float)(playerentity.Stats.PermanentPersonality * playerentity.Stats.PermanentLuck * playerentity.Skills.GetPermanentSkillValue(DaggerfallConnect.DFCareer.Skills.Mercantile)) / 1000000));

            Profiler.EndSample();

            return bonusRate;

        }

        private int CalculateBonusGold(int index, float bonusRate)
        {
            return (int)((bonusRate / 100) * DaggerfallBankManager.BankAccounts[index].accountGold);
        }

        #endregion


        private void WriteRegionFlags()
        {
            const long DaysForRegionFlagRefresh = 55500;

            Profiler.BeginSample(ProfilingTag + nameof(WriteRegionFlags));

            long CurrentDate = DaggerfallUnity.Instance.WorldTime.DaggerfallDateTime.ToClassicDaggerfallTime() + ConversionTime;
            long DaysPassed = CurrentDate - LastCheckoutDate + RegionEventsRemainedDays;

            if (DaysPassed >= DaysForRegionFlagRefresh)
            {

                for (byte i = 0; i < BankStructSize; i++)
                {

                    int bankgold = DaggerfallBankManager.BankAccounts[i].accountGold;

                    if (bankgold > 0)
                    {
                        bool[] record_flags = playerentity.RegionData[i].Flags;
                        string RegionName = DaggerfallUnity.Instance.ContentReader.MapFileReader.GetRegionName(i);

                        if (record_flags[3] || record_flags[5] || record_flags[8] || record_flags[11])
                        {
                            byte flagsPacked = (byte)(
                              ((record_flags[3] ? 1 : 0) << 0) |    //War Lost
                              ((record_flags[5] ? 1 : 0) << 1) |    //Plague
                              ((record_flags[8] ? 1 : 0) << 2) |    //Famine
                              ((record_flags[11] ? 1 : 0) << 3)     //Crime Wave
                            );

                            int goldlost = bankgold * PercentageLost / 100;

                            if (goldlost != 0)
                            {
                                DaggerfallBankManager.BankAccounts[i].accountGold -= goldlost;
                                DaggerfallUI.AddHUDText(RegionEventsMessageHandler(RegionEventMessage.DISASTER, RegionName, flagsPacked, goldlost), MessageDelay);
                            }
                            else
                            {

                                DaggerfallUI.AddHUDText(RegionEventsMessageHandler(RegionEventMessage.DISASTER_NO_LOSS, RegionName, flagsPacked), MessageDelay);

                            }
                        }

                        if (record_flags[2])
                        {
                            int goldwon = bankgold * SpoilsOfWar / 100;

                            if (goldwon != 0)
                            {
                                goldwon = AddCappedGold(i, goldwon);
                                DaggerfallUI.AddHUDText(RegionEventsMessageHandler(RegionEventMessage.WAR_WON, RegionName, 0, goldwon), MessageDelay);
                            }
                            else
                            {

                                DaggerfallUI.AddHUDText(RegionEventsMessageHandler(RegionEventMessage.WAR_WON_NO_GAIN, RegionName), MessageDelay);

                            }

                        }


                    }

                }


                RegionEventsRemainedDays = DaysPassed % DaysForRegionFlagRefresh;
                LastCheckoutDate = CurrentDate;


            }

            Profiler.EndSample();

        }

        #region PrisonConsequences

        private static bool IsRegionBanished(int regionIndex)
        {
            return (playerentity.RegionData[regionIndex].SeverePunishmentFlags & 1) != 0;
        }

        private void SyncBanishedRegion(int i)
        {
            if (bankstruct[i] != null && IsRegionBanished(i) == true)
            {
                bankstruct[i].SetBanished(true);
                bankstruct[i].ResetDeposit();
            }
        }

        private void SyncBanished()
        {
            for (int i = 0; i < BankStructSize; i++)
                SyncBanishedRegion(i);
        }

        private void PunishBanishment(object sender, EventArgs eventargs)
        {
            Profiler.BeginSample(ProfilingTag + nameof(PunishBanishment));

            IUserInterfaceWindow top = DaggerfallUI.UIManager.TopWindow;
            int index = GameManager.Instance.PlayerGPS.CurrentRegionIndex;


            if (bankstruct[index] != null && IsRegionBanished(index) == true && bankstruct[index].IsBanished() == false)
            {
                bankstruct[index].SetBanished(true);
                bankstruct[index].ResetDeposit();
                DaggerfallUI.AddHUDText(PrisonMessageHandler(PrisonMessage.BANISH), MessageDelay);
            }
            else if (top is DaggerfallMerchantServicePopupWindow && GameManager.Instance.PlayerEnterExit.BuildingType == DFLocation.BuildingTypes.Bank && IsRegionBanished(index))
            {

                StaticNPC currentNPC = QuestMachine.Instance.LastNPCClicked;

                DaggerfallUI.UIManager.PopWindow();

                if (currentNPC != null && currentNPC.Data.factionID == 510)
                {
                    if (DaggerfallBankManager.HasLoan(index) == true)
                    {
                        string WindowMessage = BannedWithLoanMsg + " (" + DaggerfallBankManager.BankAccounts[index].loanTotal + " gold)";
                        ShowDecisionWindow(WindowMessage, () => RepayLoanWhileBanished(index));
                    }
                    else
                    {
                        currentNPC.gameObject.SetActive(false);
                        DaggerfallUI.MessageBox(RaceBanMessage(playerentity.RaceTemplate.Name), true);
                    }
                }

            }

            Profiler.EndSample();
        }

        private void RepayLoanWhileBanished(int regionIndex)
        {
            int loanTotal = DaggerfallBankManager.BankAccounts[regionIndex].loanTotal;
            int accountGold = DaggerfallBankManager.BankAccounts[regionIndex].accountGold;

            if (playerentity.GetGoldAmount() + accountGold < loanTotal)
            {
                DaggerfallUI.MessageBox((int)TransactionResult.NOT_ENOUGH_GOLD);
                return;
            }

            int fromAccount = Math.Min(accountGold, loanTotal);

            if (fromAccount > 0)
                DaggerfallBankManager.MakeTransaction(TransactionType.Repaying_loan_from_account, fromAccount, regionIndex);

            int remaining = DaggerfallBankManager.BankAccounts[regionIndex].loanTotal;

            if (remaining > 0)
                DaggerfallBankManager.MakeTransaction(TransactionType.Repaying_loan, remaining, regionIndex);


        }

        private void PunishPrison()
        {
            Profiler.BeginSample(ProfilingTag + nameof(PunishPrison));

            int index = GameManager.Instance.PlayerGPS.CurrentRegionIndex;

            if (bankstruct[index] != null && bankstruct[index].GetBankDepositDate() != 0)
            {
                bankstruct[index].ResetDeposit();
                DaggerfallUI.AddHUDText(PrisonMessageHandler(PrisonMessage.PRISON), MessageDelay);
            }

            Profiler.EndSample();
        }

        #endregion

        #region LOC Functionality
        private static bool PlayerHasLOC()
        {

            return GameManager.Instance.PlayerEntity.Items.GetItem(ItemGroups.MiscItems, (int)MiscItems.Letter_of_credit) != null;

        }

        private void CheckLetterOfCredit(object sender, EventArgs eventargs)
        {
            if (DaggerfallUI.UIManager.TopWindow is DaggerfallBankingWindow)
                HadLOC = PlayerHasLOC();
        }

        private void LetterOfCreditWithdrawn(TransactionType type, TransactionResult result, int amount)
        {
            if (result == TransactionResult.NONE)
                HadLOC = true;
        }

        private bool IsValidDeposit(TransactionType type, int amount)
        {
            if (type == TransactionType.Depositing_LOC)
            {
                bool valid = HadLOC;
                HadLOC = false;
                return valid;
            }

            return amount != 0;
        }

        #endregion

        private int AddCappedGold(int index, int amount)
        {

            if (amount > GoldCap)
                amount = GoldCap;

            DaggerfallBankManager.BankAccounts[index].accountGold += amount;

            return amount;

        }

        #region SaveMethods


        public Type SaveDataType
        {
            get { return typeof(BanksRemasteredSaveData); }
        }

        public object NewSaveData()
        {
            Profiler.BeginSample(ProfilingTag + nameof(NewSaveData));

            BanksRemasteredSaveData saveData = new BanksRemasteredSaveData
            {
                bankstruct = new BankExpanded[BankStructSize],
                LoadedFirstTime = false,
                RegionEventsRemainedDays = 0,
                LastCheckoutDate = 0,
                DepositsActive = false

            };

            Profiler.EndSample();

            return saveData;
        }


        public object GetSaveData()
        {

            Profiler.BeginSample(ProfilingTag + nameof(GetSaveData));

            try
            {

                BanksRemasteredSaveData saveData = new BanksRemasteredSaveData
                {
                    bankstruct = new BankExpanded[BankStructSize]
                };

                for (int i = 0; i < BankStructSize; i++)
                {
                    saveData.bankstruct[i] = bankstruct[i];
                }

                saveData.LoadedFirstTime = LoadedFirstTime;
                saveData.RegionEventsRemainedDays = RegionEventsRemainedDays;
                saveData.LastCheckoutDate = LastCheckoutDate;
                saveData.DepositsActive = DepositsActive;

                Profiler.EndSample();


                return saveData;
            }
            catch
            {
                Debug.LogError(ErrorMessageHandler(BankModErrors.GET_SAVE_ERROR));
                Profiler.EndSample();
                return null;
            }


        }


        public void RestoreSaveData(object saveData)
        {
            Profiler.BeginSample(ProfilingTag + nameof(RestoreSaveData));

            try
            {

                BanksRemasteredSaveData bankSaveData = (BanksRemasteredSaveData)saveData;
                bankstruct = new BankExpanded[BankStructSize];

                for (int i = 0; i < BankStructSize; i++)
                {
                    bankstruct[i] = bankSaveData.bankstruct[i];
                }

                if (BankBan == true)
                    SyncBanished();

                LoadedFirstTime = bankSaveData.LoadedFirstTime;
                RegionEventsRemainedDays = bankSaveData.RegionEventsRemainedDays;
                LastCheckoutDate = bankSaveData.LastCheckoutDate;
                DepositsActive = bankSaveData.DepositsActive;
                HasLoadedData = true;

                SyncDepositState();

            }
            catch
            {
                Debug.LogError(ErrorMessageHandler(BankModErrors.LOAD_SAVE_ERROR));
            }

            Profiler.EndSample();

        }

        #endregion


    }

}
