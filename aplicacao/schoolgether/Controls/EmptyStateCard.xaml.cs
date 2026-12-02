namespace schoolgether.Controls
{
    public partial class EmptyStateCard : Border
    {
        public static readonly BindableProperty IconProperty = BindableProperty.Create(
            nameof(Icon), typeof(string), typeof(EmptyStateCard), string.Empty,
            propertyChanged: (bindable, _, novo) => ((EmptyStateCard)bindable).IconLabel.Text = (string)novo);

        public static readonly BindableProperty TitleProperty = BindableProperty.Create(
            nameof(Title), typeof(string), typeof(EmptyStateCard), string.Empty,
            propertyChanged: (bindable, _, novo) => ((EmptyStateCard)bindable).TitleLabel.Text = (string)novo);

        public static readonly BindableProperty DescriptionProperty = BindableProperty.Create(
            nameof(Description), typeof(string), typeof(EmptyStateCard), string.Empty,
            propertyChanged: (bindable, _, novo) => ((EmptyStateCard)bindable).DescriptionLabel.Text = (string)novo);

        public EmptyStateCard()
        {
            InitializeComponent();
        }

        public string Icon
        {
            get => (string)GetValue(IconProperty);
            set => SetValue(IconProperty, value);
        }

        public string Title
        {
            get => (string)GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        public string Description
        {
            get => (string)GetValue(DescriptionProperty);
            set => SetValue(DescriptionProperty, value);
        }
    }
}
