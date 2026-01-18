// bug issue [1]
﻿using isPlayer;
using isPlayer.Views;

public interface IDialogService
{
    void ShowAbout();
}

public class DialogService : IDialogService
{
    public void ShowAbout()
    {
        var win = new AboutWindow
        {
            Owner = App.Current.MainWindow
        };
        win.ShowDialog();
    }
}
