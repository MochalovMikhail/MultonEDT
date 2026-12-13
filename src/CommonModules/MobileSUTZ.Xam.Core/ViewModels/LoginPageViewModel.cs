using MobileSUTZ.Xam.Core;
using MobileSUTZ.Xam.Core.AppSettings;
using MobileSUTZ.Xam.Core.Helpers;
using MobileSUTZ.Xam.Core.Services;
using MobileSUTZ.Xam.Utils.Deviceinfo;
using MobileSUTZ.Xam.Web.ServiceReference;
using MobileSUTZ.Xam.Web.WebServices;
using NLog;
using Prism.Commands;
using Prism.Navigation;
using Prism.Services.Dialogs;
using ReactiveUI;
using ReactiveUI.Fody.Helpers;
using System;
using System.ComponentModel;
using System.IO;
using System.Reactive;
using System.Threading;
using System.Windows.Input;
using Xamarin.Essentials;
using Xamarin.Forms;

namespace MobileSUTZ.Xam.Core.ViewModels
{
    public class LoginPageViewModel : ReactiveObject, INavigationAware, IDisposable
    {
        internal readonly IDialogService _dialogService;
        internal readonly INavigationService _navigationService;

        internal static Logger logger = LogManager.GetCurrentClassLogger();
        private bool disposedValue;

        [Reactive] public string Username { get; set; }
        [Reactive] public string UserMessage { get; set; }

        [Reactive] public string Password { get; set; }

        [Reactive] public bool AreCredentialsInvalid { get; set; }

        public DelegateCommand AuthenticateCommand { get; }
        public DelegateCommand ExitCommand { get; }

        private Timer _timer;

        public LoginPageViewModel(IDialogService dialogService, INavigationService navigationService)
        {
            _dialogService = dialogService;
            _navigationService = navigationService;

            AuthenticateCommand = new DelegateCommand(async () =>
            {
                UserMessage = "";
                AreCredentialsInvalid = !await UserAuthenticatedAsync();
                if (AreCredentialsInvalid) return;

                App.IsUserLoggedIn = true;
                logger.Trace($"LoginPageViewModel вызов _navigationService.GoBackAsync(useModalNavigation: true, animated: true)");
                var iResult = await _navigationService.GoBackAsync(useModalNavigation: true, animated: true);
                if (!iResult.Success)
                {
                    logger.Error($"LoginPageViewModel исключение: {iResult.Exception}");
                }
            });

            ExitCommand = new DelegateCommand(() =>
            {
                SessionTimeHelper.LastInputTime = DateTime.Now;
                _dialogService.ShowDialog("CustomMessageView_320", new DialogParameters { { "message", "Вы действительно хотите завершить работу?" } }, OnDialogClosed);
            });

            SessionTimeHelper.LastInputTime = DateTime.Now;
        }

        private async Task<bool> UserAuthenticatedAsync()
        {
            string strFuncName = @"UserAuthenticated:";

            SessionTimeHelper.LastInputTime = DateTime.Now;

            if (string.IsNullOrEmpty(Username))
            {
                return false;
            }

            TerminalSessionInfo tsi = MobileUserSecurity.getRDPClientNameAddress();
            string strFullClientInfo =
                $"Информация по подключению клиента: " +
                $"\n ip: '{tsi?.IpAddress}'" +
                $"\n mac: '{tsi?.MacAddress}'" +
                $"\n WinStationName: '{tsi?.WinStationName}'" +
                $"\n rdp-ClientName: '{tsi?.ClientName}'" +
                $"\n rdp-UserName: '{tsi?.UserName}'" +
                $"\n ШК пользователя 1С: '{Username}'";

            WebServices ws = new WebServices(@"empty");
            ReturnMessage rm = await ws.executeWS_OperationAutorizationAsync(Username, 20, "");

            if (rm.ReturnCode != 0)
            {
                logger.Trace($"{strFuncName} \n {strFullClientInfo} Отмена авторизации пользователя по штрих-коду '{Username}':{rm.ReturnTextFullMessage}");
                UserMessage = $"{rm.ReturnTextUserMessage}";
                Username = "";
                return false;
            }

            if (rm.ReturnTextShortMessage.Length > 30)
            {
                bool createdNew = OnStartupCheck(rm.ReturnTextShortMessage);
                if (!createdNew)
                {
                    Username = "";
                    UserMessage = $"Ошибка авторизации: пользователь {rm.ReturnTextUserMessage} уже авторизован и работает в системе!";
                    logger.Trace($"{strFuncName} \n {strFullClientInfo} {UserMessage}");
                    return false;
                }
            }

            UserMessage = "";
            UserSettings.IpAddress = tsi.IpAddress;
            UserSettings.MacAddress = tsi.MacAddress;
            UserSettings.RDPUserName = tsi.UserName;
            UserSettings.RDPClientName = tsi.ClientName;
            UserSettings.UserNameGUID = rm.ReturnTextShortMessage;
            UserSettings.UserNameString = rm.ReturnTextUserMessage;

            strFullClientInfo +=
                $"\n идентификатор пользователя 1С:'{rm.ReturnTextShortMessage}'" +
                $"\n наименование пользователя 1С: '{rm.ReturnTextUserMessage}'";

            logger.Trace($"{strFuncName} \n {strFullClientInfo}");
            return true;
        }

        private void OnDialogClosed(IDialogResult result)
        {
            if (result.Exception != null)
            {
                var e = result.Exception;
                Console.WriteLine($"Dialog failed. {(e.InnerException ?? e).Message}");
                return;
            }

            if (result.Parameters.ContainsKey("accepted"))
            {
                var status = result.Parameters.GetValue<bool>("accepted");
                if (status)
                {
                    _timer?.Dispose();
                    App.Current?.Quit();
                }
            }
        }

        public bool OnStartupCheck(string applicationId)
        {
            bool createdNew;
            try
            {
                createdNew = UserSettings.PreventMultipleInstance(applicationId);
            }
            catch
            {
                logger?.Error($"OnStartupCheck: ошибка блокировки ресурса по id={applicationId}");
                createdNew = true;
            }
            return createdNew;
        }

        public void OnNavigatedTo(INavigationParameters parameters)
        {
#if DEBUG || DEBUG_320_240 || DEBUG320_AUTO
            Username = "2100000000029";
            AuthenticateCommand.Execute();
#endif

            if (App.IsUserLoggedIn)
                _navigationService.NavigateAsync(new PageNames().MainPage, animated: true);
            else
                _timer = new Timer(checkTime, null, 300000, 300000);
        }

        private void checkTime(Object obj)
        {
            if (DateTime.Now - SessionTimeHelper.LastInputTime >= TimeSpan.FromHours(0.17))
            {
                logger.Trace("checkTime: выход из программы по истечению таймера.");
                _timer.Dispose();
                MainThread.BeginInvokeOnMainThread(() => { });
            }
        }

        public void OnNavigatedFrom(INavigationParameters parameters) { }

        public void Initialize(INavigationParameters parameters) { }

        protected virtual void Dispose(bool disposing)
        {
            if (!disposedValue)
            {
                if (disposing)
                {
                    _timer?.Dispose();
                }
                disposedValue = true;
            }
        }

        ~LoginPageViewModel()
        {
            Dispose(disposing: false);
        }

        public void Dispose()
        {
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }
    }
}