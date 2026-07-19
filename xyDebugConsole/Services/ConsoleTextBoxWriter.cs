using Avalonia.Controls;
using Avalonia.Threading;
using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace xyDebugConsole.Services
{
    /// <summary>
    /// A <see cref="TextWriter"/> that appends everything written to it into an Avalonia
    /// <see cref="TextBox"/>, auto-scrolling to the newest line. All writes are marshalled onto
    /// the UI thread via <see cref="Dispatcher.UIThread"/>, so this writer is safe to call from
    /// any thread. Typical uses: pass it to <see cref="Console.SetOut"/>/<see cref="Console.SetError"/>
    /// to mirror console output into a GUI, or wrap it as the target for a
    /// <c>DebugConsoleSink</c>.
    /// </summary>
    public class ConsoleTextBoxWriter : TextWriter
    {
        private readonly TextBox _output;

        /// <summary>
        /// Creates a writer that appends to <paramref name="output"/>. Does not take ownership of
        /// <paramref name="output"/>; the caller remains responsible for the control's lifetime.
        /// </summary>
        public ConsoleTextBoxWriter(TextBox output)
        {
            _output = output;
        }

        /// <summary>
        /// Appends <paramref name="value"/> plus a newline to the target <see cref="TextBox"/> and
        /// scrolls to it. Posted to the UI thread and returns immediately without waiting for the
        /// UI update to complete; use <see cref="WriteAsync(string)"/> if you need to await it.
        /// </summary>
        public override void Write(string? value)
        {
            Dispatcher.UIThread.Post
            (
                () =>
                    {
                        _output.Text += value + Environment.NewLine;
                        UpdateCaretAndScroll();
                    }
            );
        }

        /// <summary>
        /// Appends <paramref name="value"/> plus a newline to the target <see cref="TextBox"/> and
        /// scrolls to it, awaiting completion of the UI update.
        /// </summary>
        public override async Task WriteAsync( string? value)
        {
            await Dispatcher.UIThread.InvokeAsync
            (
                () =>
                {
                    _output.Text += value + Environment.NewLine;
                    UpdateCaretAndScroll();
                }
            );
        }

        private void UpdateCaretAndScroll()
        {
            _output.CaretIndex = _output.Text!.Length;
            // Split the text into lines based on Environment.NewLine
            var lines = _output.Text.Split(new[] { Environment.NewLine }, StringSplitOptions.None);
            int lineIndex = lines.Length - 1;
            // Ensure that the lineIndex is at least zero
            if (lineIndex < 0)
            {
                lineIndex = 0;
            }
            _output.ScrollToLine(lineIndex);
        }

        /// <inheritdoc />
        public override Encoding Encoding => Encoding.UTF8;
    }
}
