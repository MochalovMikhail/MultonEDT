using MobileSUTZ.Xam.Core.ViewModels;
using MobileSUTZ.Xam.Core.Services;
using MobileSUTZ.Xam.Core.Dialogs;
using Moq;
using Xunit;
using System.Threading.Tasks;
using Prism.Navigation;
using Prism.Services.Dialogs;

namespace MobileSUTZ.Xam.Tests.Core.ViewModels
{
    public class LoginPageViewModelTests
    {
        private readonly Mock<IDialogService> _dialogServiceMock;
        private readonly Mock<INavigationService> _navigationServiceMock;
        private readonly Mock<ITerminalSessionInfoService> _terminalSessionInfoServiceMock;
        private readonly Mock<IWebServices> _webServicesMock;
        private readonly Mock<IUserSettings> _userSettingsMock;
        private readonly LoginPageViewModel _viewModel;

        public LoginPageViewModelTests()
        {
            _dialogServiceMock = new Mock<IDialogService>();
            _navigationServiceMock = new Mock<INavigationService>();
            _terminalSessionInfoServiceMock = new Mock<ITerminalSessionInfoService>();
            _webServicesMock = new Mock<IWebServices>();
            _userSettingsMock = new Mock<IUserSettings>();

            _viewModel = new LoginPageViewModel(
                _dialogServiceMock.Object,
                _navigationServiceMock.Object);
        }

        [Fact]
        public async Task AuthenticateCommand_ShouldSetAreCredentialsInvalid_WhenUsernameIsEmpty()
        {
            _viewModel.Username = "";

            _viewModel.AuthenticateCommand.Execute();

            Assert.True(_viewModel.AreCredentialsInvalid);
        }

        [Fact]
        public async Task AuthenticateCommand_ShouldNavigateBack_WhenAuthenticationIsSuccessful()
        {
            _viewModel.Username = "testUser";
            _webServicesMock.Setup(ws => ws.executeWS_OperationAutorizationAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string>()))
                .ReturnsAsync(new ReturnMessage { ReturnCode = 0 });

            _viewModel.AuthenticateCommand.Execute();

            _navigationServiceMock.Verify(n => n.GoBackAsync(useModalNavigation: true, animated: true), Times.Once);
        }

        [Fact]
        public async Task AuthenticateCommand_ShouldSetUserMessage_WhenAuthenticationFails()
        {
            _viewModel.Username = "testUser";
            _webServicesMock.Setup(ws => ws.executeWS_OperationAutorizationAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string>()))
                .ReturnsAsync(new ReturnMessage { ReturnCode = 1, ReturnTextUserMessage = "Authentication failed" });

            _viewModel.AuthenticateCommand.Execute();

            Assert.Equal("Authentication failed", _viewModel.UserMessage);
        }

        [Fact]
        public void ExitCommand_ShouldShowDialog()
        {
            _viewModel.ExitCommand.Execute();

            _dialogServiceMock.Verify(d => d.ShowDialog("CustomMessageView_320", It.IsAny<DialogParameters>(), It.IsAny<Action<IDialogResult>>()), Times.Once);
        }
    }
}