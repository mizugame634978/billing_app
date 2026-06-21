using System.Net.Http;
using Prism.Mvvm;

namespace BillingClient.Core.ViewModels;

/// <summary>
/// API を呼ぶ ViewModel の共通基底。失敗を握り潰さず、ユーザ向けの <see cref="ErrorMessage"/> に載せる
/// (#0012)。API 呼び出しは <see cref="RunGuardedAsync"/> で包み、成功時はエラーをクリアする。
/// </summary>
public abstract class ViewModelBase : BindableBase
{
    private string _errorMessage = string.Empty;

    public string ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(ref _errorMessage, value))
                RaisePropertyChanged(nameof(HasError));
        }
    }

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    protected void ClearError() => ErrorMessage = string.Empty;

    /// <summary>API 操作を実行し、例外をユーザ向けメッセージとして <see cref="ErrorMessage"/> に載せる。</summary>
    protected async Task RunGuardedAsync(Func<Task> action, string failMessage)
    {
        ClearError();
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"{failMessage}: {Describe(ex)}";
        }
    }

    /// <summary>例外を利用者に分かる短い日本語にする(接続不可 / HTTP エラーを区別)。</summary>
    private static string Describe(Exception ex) => ex switch
    {
        HttpRequestException { StatusCode: { } code } => $"サーバエラー (HTTP {(int)code})",
        HttpRequestException => "サーバに接続できませんでした",
        _ => ex.Message,
    };
}
