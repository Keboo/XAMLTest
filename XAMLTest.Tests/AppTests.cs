using MaterialDesignThemes.Wpf;
using XamlTest;
using XamlTest.Tests.TestControls;

[assembly: GenerateHelpers(typeof(ColorZone))]
namespace XamlTest.Tests;

[TestClass]
public class AppTests
{
    [NotNull]
    public TestContext? TestContext { get; set; }
    
    [TestMethod]
    public async Task OnStartRemote_LaunchesRemoteApp()
    {
        await using var app = await App.StartRemote<XAMLTest.TestApp.App>(TestContext.WriteLine);
        await using var recorder = new TestRecorder(app);
        IWindow? window = await app.GetMainWindow();
        Assert.AreEqual("Test App Window", await window!.GetTitle());

        recorder.Success();
    } 

    [TestMethod]
    public async Task CanGenerateTypedElement_ForCustomControlInRemoteApp()
    {
        await using var app = await App.StartRemote<XAMLTest.TestApp.App>(TestContext.WriteLine);
        await using var recorder = new TestRecorder(app);
        IWindow? window = await app.GetMainWindow();
        Assert.IsNotNull(window);

        IVisualElement<ColorZone> colorZone = await window.GetElement<ColorZone>("/ColorZone");

        Assert.AreEqual(ColorZoneMode.PrimaryMid, await colorZone.GetMode());

        recorder.Success();
    }

    [TestMethod]
    public async Task CanGenerateTypedElement_ForCustomControlInXaml()
    {
        await using var app = await App.StartRemote<XAMLTest.TestApp.App>(TestContext.WriteLine);
        await using var recorder = new TestRecorder(app);
        app.DefaultXmlNamespaces.Add("materialDesign", "http://materialdesigninxaml.net/winfx/xaml/themes");
        IWindow? window = await app.GetMainWindow();
        Assert.IsNotNull(window);

        IVisualElement<ColorZone> colorZone = await window.SetXamlContent<ColorZone>(@"
<materialDesign:ColorZone Mode=""PrimaryLight"">
    <TextBlock Text=""Test Header"" x:Name=""Header"" HorizontalAlignment=""Center"" Margin=""0,15"" />
</materialDesign:ColorZone>");

        Assert.AreEqual(ColorZoneMode.PrimaryLight, await colorZone.GetMode());

        recorder.Success();
    }

    [TestMethod]
    public async Task OnCreateWindow_CanReadTitle()
    {
        await using var app = await App.StartRemote(TestContext.WriteLine);
        await using var recorder = new TestRecorder(app);

        await app.InitializeWithDefaults(Assembly.GetExecutingAssembly().Location);
        IWindow window = await app.CreateWindowWithContent("", title: "Test Window Title");

        Assert.AreEqual("Test Window Title", await window.GetTitle());

        recorder.Success();
    }

    [TestMethod]
    public async Task OnCreateWindow_CanUseCustomWindow()
    {
        await using var app = await App.StartRemote(TestContext.WriteLine);
        await using var recorder = new TestRecorder(app);

        await app.InitializeWithDefaults(Assembly.GetExecutingAssembly().Location);

        IWindow window = await app.CreateWindow<TestWindow>();

        Assert.AreEqual("Custom Test Window", await window.GetTitle());

        recorder.Success();
    }

    [TestMethod]
    public async Task OnGetMainWindow_ReturnsNullBeforeWindowCreated()
    {
        await using var app = await App.StartRemote(TestContext.WriteLine);
        await using var recorder = new TestRecorder(app);

        await app.InitializeWithDefaults(Assembly.GetExecutingAssembly().Location);

        IWindow? mainWindow = await app.GetMainWindow();

        Assert.IsNull(mainWindow);

        recorder.Success();
    }

    [TestMethod]
    public async Task OnGetMainWindow_AfterMainWindowShownReturnsMainWindow()
    {
        await using var app = await App.StartRemote(TestContext.WriteLine);
        await using var recorder = new TestRecorder(app);

        await app.InitializeWithDefaults(Assembly.GetExecutingAssembly().Location);

        IWindow window1 = await app.CreateWindowWithContent("");
        IWindow window2 = await app.CreateWindowWithContent("");

        IWindow? mainWindow = await app.GetMainWindow();

        Assert.AreEqual(window1, mainWindow);

        recorder.Success();
    }

    [TestMethod]
    public async Task OnGetWindows_ReturnsAllWindows()
    {
        await using var app = await App.StartRemote(TestContext.WriteLine);
        await using var recorder = new TestRecorder(app);

        await app.InitializeWithDefaults(Assembly.GetExecutingAssembly().Location);

        IWindow window1 = await app.CreateWindowWithContent("");
        IWindow window2 = await app.CreateWindowWithContent("");

        IReadOnlyList<IWindow> windows = await app.GetWindows();

        CollectionAssert.AreEqual(new[] { window1, window2 }, windows.ToArray());

        recorder.Success();
    }

    [TestMethod]
    public async Task OnStartWithDebugger_LaunchesWithDebugFlag()
    {
        if (!Debugger.IsAttached)
        {
            Assert.Inconclusive("This test must be run with a debugger attached");
        }
        await using var app = await App.StartRemote<XAMLTest.TestApp.App>(TestContext.WriteLine);
        await using var recorder = new TestRecorder(app);

        IWindow? window = await app.GetMainWindow();

        Assert.IsNotNull(window);
        object? tag = await window.GetTag();

        Assert.IsTrue(tag?.ToString()?.Contains("--debug"));
    }

    [TestMethod]
    [Ignore("This test only handle Win32 apps, not anything with CoreWindow")]
    public async Task OnStartWithMinimizeOtherWindows_MinimizesWindows()
    {
        Process? notepadProcess = null;
        try
        {
            notepadProcess = Process.Start("notepad.exe");
            await Wait.For(() => 
            {
                notepadProcess.Refresh();
                if (notepadProcess.HasExited)
                {
                    notepadProcess = Process.GetProcesses()
                        .Where(x => string.Equals(x.ProcessName, "Notepad", StringComparison.InvariantCultureIgnoreCase))
                        .FirstOrDefault();
                }
                return Task.FromResult(notepadProcess?.MainWindowHandle is { } handle && handle != IntPtr.Zero);
            }, new Retry(10, TimeSpan.FromSeconds(10)));
            IntPtr hWnd = notepadProcess.MainWindowHandle;
            Assert.AreNotEqual(IntPtr.Zero, hWnd);

            Windows.Win32.UI.WindowsAndMessaging.WINDOWPLACEMENT placement = new() { length = (uint)System.Runtime.InteropServices.Marshal.SizeOf<Windows.Win32.UI.WindowsAndMessaging.WINDOWPLACEMENT>() };
            Windows.Win32.PInvoke.GetWindowPlacement(new Windows.Win32.Foundation.HWND(hWnd), ref placement);
            Windows.Win32.UI.WindowsAndMessaging.SHOW_WINDOW_CMD windowState = placement.showCmd;
            Assert.AreNotEqual(Windows.Win32.UI.WindowsAndMessaging.SHOW_WINDOW_CMD.SW_SHOWMINIMIZED, windowState);

            await using var app = await App.StartRemote(new AppOptions<XAMLTest.TestApp.App>
            {
                LogMessage = TestContext.WriteLine,
                MinimizeOtherWindows = true
            });

            IWindow? window = await app.GetMainWindow();
            Assert.IsNotNull(window);

            placement = new() { length = (uint)System.Runtime.InteropServices.Marshal.SizeOf<Windows.Win32.UI.WindowsAndMessaging.WINDOWPLACEMENT>() };
            Windows.Win32.PInvoke.GetWindowPlacement(new Windows.Win32.Foundation.HWND(hWnd), ref placement);
            windowState = placement.showCmd;
            Assert.AreEqual(Windows.Win32.UI.WindowsAndMessaging.SHOW_WINDOW_CMD.SW_SHOWMINIMIZED, windowState);
        }
        finally
        {
            notepadProcess?.Kill();
        }
    }

    [TestMethod]
    public async Task OnRemoteExecute_CanExecuteDelegate()
    {
        await using IApp app = await App.StartRemote(TestContext.WriteLine);
        await app.InitializeWithDefaults(Assembly.GetExecutingAssembly().Location);

        await using var recorder = new TestRecorder(app);

        static void ChangeCulture(Application _)
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("da-DK");
        }
        await app.RemoteExecute<Application>(ChangeCulture);

        IWindow window = await app.CreateWindowWithContent("");

        await window.RemoteExecute(AssertCulture);

        static void AssertCulture(Window window)
        {
            var expectedCulture = CultureInfo.GetCultureInfo("da-DK");
            Assert.AreEqual(expectedCulture, CultureInfo.CurrentCulture);
        }

        recorder.Success();
    }

    [TestMethod]
    [DataRow("Async result")]
    [DataRow(null)]
    public async Task OnRemoteExecute_CanAwaitAsyncDelegateWithReturnValue(string? expected)
    {
        await using IApp app = await App.StartRemote(TestContext.WriteLine);
        await app.InitializeWithDefaults(Assembly.GetExecutingAssembly().Location);
        await using var recorder = new TestRecorder(app);

        string? result = await app.RemoteExecute<Application, string?, string?>(GetResult, expected);

        Assert.AreEqual(expected, result);
        recorder.Success();

        static async Task<string?> GetResult(Application application, string? value)
        {
            await Task.Delay(10, CancellationToken.None);
            application.Dispatcher.VerifyAccess();
            return value;
        }
    }

    [TestMethod]
    public async Task OnRemoteExecute_AsyncDelegateExceptionIsReported()
    {
        await using IApp app = await App.StartRemote(TestContext.WriteLine);
        await app.InitializeWithDefaults(Assembly.GetExecutingAssembly().Location);
        await using var recorder = new TestRecorder(app);

        XamlTestException exception = await Assert.ThrowsAsync<XamlTestException>(
            () => app.RemoteExecute<Application, string, string>(ThrowAfterAwait, "Async", " failure"));

        StringAssert.Contains(exception.Message, "Async failure");
        recorder.Success();

        static async Task ThrowAfterAwait(Application _, string prefix, string suffix)
        {
            await Task.Delay(10, CancellationToken.None);
            throw new InvalidOperationException(prefix + suffix);
        }
    }
}
