using System;
using System.Threading.Tasks;

namespace ChatInputSoftWrap.Extensions;

/// <summary>
/// Extensions for handling IAsyncDispose a little easier.
/// </summary>
public static class AsyncDisposableExtensions {
    extension(IAsyncDisposable? asyncDisposable) {

        /// <summary>
        /// Allows awaiting a nullable async disposables dispose.
        /// </summary>
        public async Task DisposeAsyncSafe() {
            if (asyncDisposable is null) return;

            await asyncDisposable.DisposeAsync();
        }
    }
}
