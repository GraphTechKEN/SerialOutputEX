using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

public class DebugConsole
{
    [DllImport("kernel32.dll")]
    private static extern bool AllocConsole();

    [DllImport("kernel32.dll")]
    private static extern bool FreeConsole();

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetConsoleWindow();

    [DllImport("kernel32.dll")]
    private static extern bool SetConsoleCtrlHandler(ConsoleCtrlDelegate handler, bool add);

    [DllImport("user32.dll")]
    private static extern IntPtr GetSystemMenu(IntPtr hWnd, bool bRevert);

    [DllImport("user32.dll")]
    private static extern bool DeleteMenu(IntPtr hMenu, uint uPosition, uint uFlags);

    private delegate bool ConsoleCtrlDelegate(uint ctrlType);

    private const uint SC_CLOSE = 0xF060;
    private const uint MF_BYCOMMAND = 0x00000000;

    // GCで回収されないよう static で保持する。Ctrl+C(0) / Ctrl+Break(1) を握りつぶし、BVE本体が終了しないようにする。
    private static readonly ConsoleCtrlDelegate ctrlHandler = ctrlType => ctrlType == 0 || ctrlType == 1;

    private readonly object syncRoot = new object();
    private bool isOpen = false;

    public DebugConsole()
    {

    }

    public void Open()
    {
        /* 参考ページ：C#(Windows Formアプリケーション)でコンソールの表示、非表示、出力方法(Console.WriteLine())
         * https://github.com/murasuke/AllocConsoleCSharp
         */
        lock (syncRoot)
        {
            if (isOpen)
            {
                return;
            }

            // Console表示
            AllocConsole();
            // コンソールウィンドウの[×]ボタンで閉じるとBVE本体まで終了するため、[×]を無効にする。
            // (閉じるときは、右クリックメニューの「デバッグコンソール 表示」のチェックを外す)
            try
            {
                IntPtr hWnd = GetConsoleWindow();
                if (hWnd != IntPtr.Zero)
                {
                    IntPtr hMenu = GetSystemMenu(hWnd, false);
                    if (hMenu != IntPtr.Zero)
                    {
                        DeleteMenu(hMenu, SC_CLOSE, MF_BYCOMMAND);
                    }
                }
                // Ctrl+C / Ctrl+Break でBVE本体が終了しないようにする
                SetConsoleCtrlHandler(ctrlHandler, true);
            }
            catch
            {
            }
            // コンソールとstdoutの紐づけを行う。無くても初回は出力できるが、表示、非表示を繰り返すとエラーになる。
            Console.SetOut(TextWriter.Synchronized(new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true }));
            //コンソールの文字エンコードを指定。これがないとBVE本体からの情報が文字化けする。
            Console.OutputEncoding = Encoding.GetEncoding("utf-8");
            isOpen = true;
        }
    }

    public void Close()
    {
        lock (syncRoot)
        {
            if (!isOpen)
            {
                return;
            }

            // FreeConsole後も Console.Out は閉じたハンドルを指したままになり、
            // 他スレッドの書き込みが「ハンドルが無効です」になるため、先に出力先を捨て先へ切り替える。
            Console.SetOut(TextWriter.Synchronized(StreamWriter.Null));
            try
            {
                SetConsoleCtrlHandler(ctrlHandler, false);
            }
            catch
            {
            }
            FreeConsole();
            isOpen = false;
        }
    }
}
