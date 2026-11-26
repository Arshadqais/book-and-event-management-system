using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using BookingDesk.Services;

namespace BookingDesk.ViewModels;

public abstract partial class PageViewModel(BookingStore store) : ObservableObject
{
    public bool IsAdmin => Store.IsAdmin;

    protected BookingStore Store { get; } = store;

    [ObservableProperty] private string notice = "";
    [ObservableProperty] private bool isError;

    public void Refresh() => Perform(Load);

    protected abstract void Load();

    protected void Perform(Action operation, string success = "")
    {
        Notice = "";
        IsError = false;
        try
        {
            operation();
            Notice = success;
        }
        catch (BookingException error)
        {
            ShowError(error.Message);
        }
        catch (Exception error) when (error is SqliteException or DbUpdateException)
        {
            var sqlite = error as SqliteException ?? error.InnerException as SqliteException;
            Trace.TraceError("SQLite operation failed (code {0}).", sqlite?.SqliteErrorCode);
            ShowError(sqlite?.SqliteErrorCode is 5 or 6
                ? "The database is busy. Try again in a moment."
                : "The database could not complete the operation. Check storage and try again.");
        }
    }

    private void ShowError(string message)
    {
        IsError = true;
        Notice = message;
    }

    [RelayCommand]
    private void Reload() => Refresh();
}
