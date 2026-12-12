////////////////////////////////////////////////////////////////////
//Project Purpose: Enhancing the Daggerfall Unity Bank System     //
////////////////////////////////////////////////////////////////////
//Class Purpose: Define System Messages                           //
////////////////////////////////////////////////////////////////////
//Made by: Andrei Voicea                                          //
////////////////////////////////////////////////////////////////////

using System;
using DaggerfallWorkshop.Game;
using DaggerfallWorkshop.Game.UserInterfaceWindows;

namespace BanksOverhaul
{
    public class BankMessageHandler
    {
        public const string BannedWithLoanMsg = "We don't serve criminals, but your debt must still be paid. Repay now?";

        #region enums
        public enum DepositMessageState
        {
            DEPOSIT_ONE_DAY = 0,
            DEPOSIT = 1,
            REWARD = 2,
            FAILED_DEPOSIT = 3,
            MISSED_DEPOSIT = 4,
            ZERO_PROFIT = 5,

        }

        public enum BankModErrors
        {

            FAILED_LOAD_SETTINGS = 0,
            GET_SAVE_ERROR = 1,
            LOAD_SAVE_ERROR = 2

        }
        public enum PrisonMessage
        {

            PRISON = 0,
            BANISH = 1

        }

        public enum RegionEventMessage
        {
            DISASTER,
            DISASTER_NO_LOSS,
            WAR_WON,
            WAR_WON_NO_GAIN
        }

        #endregion
        public static string PrintBankQualityMessage(QualityType quality)
        {
            switch (quality)
            {

                case QualityType.WORST:
                    return "The walls are faded, and a few shelves with records look like they might collapse at any moment. The clerks seem bored, performing their tasks mechanically without much attention. One leans against the counter while another wears down his quill on a scrap of paper. An old guard dozes off in a corner.";

                case QualityType.POOR:
                    return "The bank has a cold atmosphere, with old but still sturdy furniture. The clerks work without haste, double-checking documents before approving transactions. A young, somewhat inattentive guard scans the room but seems more concerned about his night shift than security.";

                case QualityType.AVERAGE:
                    return "The interior is simple but well-organized. The furniture is clean, without unnecessary decorations. The clerks work efficiently but don’t seem interested in small talk. A guard patrols with an air of routine, while a discreet metal door leads to a storage area.";

                case QualityType.GOOD:
                    return "The floor is spotless, and the furniture looks new, though without any extravagance. The clerks serve customers quickly and efficiently, without excessive formalities. A well-equipped guard stands near the entrance, while the bank’s vault is visibly secured behind a metal grate.";

                case QualityType.BEST:
                    return "The room is well-lit, and documents are meticulously organized. The clerks are quick and respectful, wasting no time on unnecessary pleasantries. The guards are well-equipped and switch shifts with precision. A heavy door reinforced with metal bars protects the bank’s vault.";

            }

            return "Undefined Bank Quality";

        }

        #region RegionEvents
        public static string GetDisasterNames(byte flags)
        {

            string buffer = "";

            if ((flags & 1) != 0)
                buffer += " Lost War ";

            if (((flags >> 1) & 1) != 0)
                buffer += " Plague ";

            if (((flags >> 2) & 1) != 0)
                buffer += " Famine ";

            if (((flags >> 3) & 1) != 0)
                buffer += " Crime Waves ";

            return buffer;

        }

        public static string RegionEventsMessageHandler(RegionEventMessage regioneventcode, string regionName, byte flags = 0, int gold = 0)
        {
            switch (regioneventcode)
            {
                case RegionEventMessage.DISASTER:
                    return regionName + " is ravaged by" + GetDisasterNames(flags) + ", you lost " + gold + " gold";

                case RegionEventMessage.DISASTER_NO_LOSS:
                    return regionName + " is ravaged by" + GetDisasterNames(flags) + ", your savings were spared";

                case RegionEventMessage.WAR_WON:
                    return "War won in " + regionName + ", you got " + gold + " gold";

                case RegionEventMessage.WAR_WON_NO_GAIN:
                    return "War won in " + regionName + ", savings too small for spoils";
            }
            return "Wrong Region Event Code";
        }

        #endregion
        public static string ErrorMessageHandler(BankModErrors error)
        {

            switch (error)
            {
                case BankModErrors.FAILED_LOAD_SETTINGS:
                    return "Failed To Load Settings";
                case BankModErrors.GET_SAVE_ERROR:
                    return "Failed To Get Saved Data";

                case BankModErrors.LOAD_SAVE_ERROR:
                    return "Failed To Load Saved Data";
            }

            return "Wrong Error Code";

        }
        public static string DepositMessageHandler(DepositMessageState MessageCode, int MessageNumber = 0, int MessageNumber2 = 0)
        {
            switch (MessageCode)
            {
                case DepositMessageState.DEPOSIT_ONE_DAY:
                    return "Bonus deposit gold in " + MessageNumber + " day";

                case DepositMessageState.DEPOSIT:
                    return "Bonus deposit gold in " + MessageNumber + " days";

                case DepositMessageState.REWARD:
                    return "Your Deposit Generated " + MessageNumber.ToString() + " Gold with " + MessageNumber2.ToString() + "% rate";

                case DepositMessageState.FAILED_DEPOSIT:
                    return "Failed Deposit";

                case DepositMessageState.MISSED_DEPOSIT:
                    return "You Missed The Bonus Gold";

                case DepositMessageState.ZERO_PROFIT:
                    return "You Don't Have Enough Gold to Generate Profit";



            }
            return "Wrong Message Code";
        }

        public static string PrisonMessageHandler(PrisonMessage prisonMessage)
        {

            if (prisonMessage == PrisonMessage.PRISON)
                return "Because of your actions, the bank canceled your deposit";
            else if (prisonMessage == PrisonMessage.BANISH)
                return "You have been banned from the bank";

            return "Error showing prison message";


        }

        public static string RaceBanMessage(string PlayerRace)
        {


            if (PlayerRace == "Breton")
                return "Dog? You greet me as a breton, mongrel race of Tamriel, motherless lackeys of every great empire that conquered your home land, be gone";
            else if (PlayerRace == "Redguard")
                return "You'll have to do better than that you dust dwelling goat herder pathetic remnant of infamous Yokuda, be gone";
            else if (PlayerRace == "Nord")
                return "You'll have to do better than that you pasty faced mongrel of an upstart race, back to the slave pens where you were bred";
            else if (PlayerRace == "Dark Elf")
                return "You'll have to do better than that you ashen faced god cursed product of a daedra's bowels, be gone";
            else if (PlayerRace == "High Elf")
                return "You'll have to do better than that you yellow faced prig inbred arogant pretender to everything that the mazken hold as your birthright, be gone";
            else if (PlayerRace == "Wood Elf")
                return "You'll have to do better than that you yellow faced pointy eared monkey, be gone";
            else if (PlayerRace == "Khajiit")
                return "I expected better from you, are you the one witless khajiit in all the world? Be gone";
            else if (PlayerRace == "Argonian")
                return "You'll have to do better than that you mud crawling sap licking jumped-up reptile, crawl back to your hole";

            return "Criminals like you belong to a cross, be gone";

        }

        public static void ShowDecisionWindow(string message, Action onApprove)
        {
            DaggerfallMessageBox messageBox = new DaggerfallMessageBox(DaggerfallUI.UIManager, DaggerfallUI.UIManager.TopWindow, true);
            messageBox.SetText(message);
            messageBox.ClickAnywhereToClose = false;
            messageBox.AddButton(DaggerfallMessageBox.MessageBoxButtons.Yes);
            messageBox.AddButton(DaggerfallMessageBox.MessageBoxButtons.No);
            messageBox.OnButtonClick += (sender, button) =>
            {
                sender.CloseWindow();

                if (button == DaggerfallMessageBox.MessageBoxButtons.Yes && onApprove != null)
                    onApprove();
            };
            
            messageBox.Show();
        }

    }

}
