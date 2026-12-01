using System;
using System.Collections.ObjectModel;
using System.Linq;
using Windows.Data.Json;
using Windows.UI.Notifications;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Notifications;
using Windows.Data.Xml.Dom;

namespace Note
{
    public sealed partial class MainPage : Page
    {
        private ObservableCollection<NoteItem> Notes =
            new ObservableCollection<NoteItem>();

        private ObservableCollection<NoteItem> VisibleNotes =
            new ObservableCollection<NoteItem>();

        private NoteItem SelectedNote;

        public MainPage()
        {
            this.InitializeComponent();

            ReminderDate.Date = DateTimeOffset.Now;
            ReminderTime.Time = DateTime.Now.AddMinutes(5).TimeOfDay;

            NotesList.ItemsSource = VisibleNotes;

            LoadNotes();
            RefreshList();
        }

        private void LoadNotes()
        {
            try
            {
                if (!Windows.Storage.ApplicationData.Current
                    .LocalSettings.Values.ContainsKey("Notes"))
                    return;

                string json = Windows.Storage.ApplicationData.Current
                    .LocalSettings.Values["Notes"].ToString();

                JsonArray array = JsonArray.Parse(json);

                foreach (JsonValue value in array)
                {
                    JsonObject obj = value.GetObject();

                    Notes.Add(new NoteItem
                    {
                        Id = obj.GetNamedString("Id"),
                        Title = obj.GetNamedString("Title"),
                        Content = obj.GetNamedString("Content"),
                        Created = DateTimeOffset.Parse(
                            obj.GetNamedString("Created"))
                    });
                }
            }
            catch
            {
                Notes.Clear();
            }
        }

        private void SaveNotes()
        {
            JsonArray array = new JsonArray();

            foreach (NoteItem note in Notes)
            {
                JsonObject obj = new JsonObject();

                obj["Id"] = JsonValue.CreateStringValue(note.Id);
                obj["Title"] = JsonValue.CreateStringValue(note.Title);
                obj["Content"] = JsonValue.CreateStringValue(note.Content);
                obj["Created"] = JsonValue.CreateStringValue(
                    note.Created.ToString("o"));

                array.Add(obj);
            }

            Windows.Storage.ApplicationData.Current
                .LocalSettings.Values["Notes"] = array.Stringify();
        }

        private void RefreshList()
        {
            string query = SearchBox?.Text?.ToLower() ?? "";

            VisibleNotes.Clear();

            foreach (var note in Notes
                .Where(n =>
                    n.Title.ToLower().Contains(query) ||
                    n.Content.ToLower().Contains(query)))
            {
                VisibleNotes.Add(note);
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            string title = TitleBox.Text.Trim();
            string content = ContentBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(title))
            {
                TitleBox.Focus(FocusState.Programmatic);
                return;
            }

            if (SelectedNote == null)
            {
                SelectedNote = new NoteItem
                {
                    Id = Guid.NewGuid().ToString(),
                    Created = DateTimeOffset.Now
                };

                Notes.Add(SelectedNote);
            }

            SelectedNote.Title = title;
            SelectedNote.Content = content;

            SaveNotes();
            ScheduleReminder(title);

            RefreshList();
            ClearEditor();
        }

        private void New_Click(object sender, RoutedEventArgs e)
        {
            ClearEditor();
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (SelectedNote == null)
                return;

            Notes.Remove(SelectedNote);

            SelectedNote = null;

            SaveNotes();
            RefreshList();
            ClearEditor();
        }

        private void NotesList_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            SelectedNote = NotesList.SelectedItem as NoteItem;

            if (SelectedNote == null)
                return;

            TitleBox.Text = SelectedNote.Title;
            ContentBox.Text = SelectedNote.Content;
        }

        private void Search_TextChanged(
            object sender,
            TextChangedEventArgs e)
        {
            RefreshList();
        }

        private void ClearEditor()
        {
            SelectedNote = null;
            NotesList.SelectedItem = null;

            TitleBox.Text = "";
            ContentBox.Text = "";
        }

        private void ScheduleReminder(string title)
        {
            DateTimeOffset deliveryTime =
                ReminderDate.Date +
                ReminderTime.Time;

            if (deliveryTime <= DateTimeOffset.Now)
                return;

            try
            {
                XmlDocument xml = new XmlDocument();

                xml.LoadXml(
                    "<toast><visual><binding template='ToastGeneric'>" +
                    "<text>Напоминание</text>" +
                    "<text>" +
                    System.Security.SecurityElement.Escape(title) +
                    "</text>" +
                    "</binding></visual></toast>");

                ScheduledToastNotification notification =
                    new ScheduledToastNotification(xml, deliveryTime);

                ToastNotificationManager
                    .CreateToastNotifier()
                    .AddToSchedule(notification);
            }
            catch
            {
                // Уведомления могут быть недоступны на некоторых сборках WM10.
            }
        }
    }

    public class NoteItem
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Content { get; set; }
        public DateTimeOffset Created { get; set; }

        public string CreatedText
        {
            get { return Created.ToString("dd.MM.yyyy HH:mm"); }
        }
    }
}
