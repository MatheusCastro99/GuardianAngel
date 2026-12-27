namespace GuardianAngel.UI.Services
{
    //Opens and closes the add and edit forms once each. Without it a fast double tap stacks a second form on the first, and the
    //later save would undo the earlier one; a second close finds no form to pop, which crashes Android
    public static class ModalGuard
    {
        private static bool _isPushing;
        private static bool _isClosing;

        private const double Rise = 16; //How far below its place a form starts and ends
        private const uint ShowLength = 160;
        private const uint HideLength = 120;

        public static bool IsClosing => _isClosing;

        //Builds and pushes the form, unless one is already opening or open. The factory runs only when the form really opens.
        //The flag covers the push while it's in flight; the stack check covers a late second request after it landed
        public static async Task PushOnceAsync(INavigation navigation, Func<Page> createPage)
        {
            if (_isPushing || navigation.ModalStack.Count > 0)
            {
                return;
            }

            _isPushing = true;
            View? content;

            try
            {
                Page form = createPage();
                content = MovingContent(form);

                if (content is not null)
                {
                    content.Opacity = 0;
                    content.TranslationY = Rise;
                }

                await navigation.PushModalAsync(form);
            }
            finally
            {
                _isPushing = false;
            }

            if (content is not null)
            {
                await ShowAsync(content);
            }
        }

        //Closes the form, unless a close is already in flight or the form is no longer the one on top. So a second Cancel or Back,
        //and a save that finishes after the user already left, do nothing, and never close another form
        public static async Task CloseOnceAsync(Page form)
        {
            IReadOnlyList<Page> modals = form.Navigation.ModalStack;

            if (_isClosing || modals.Count == 0 || modals[modals.Count - 1] != form)
            {
                return;
            }

            _isClosing = true;

            try
            {
                if (MovingContent(form) is View content)
                {
                    await Task.WhenAll(
                        content.FadeToAsync(0, HideLength, Easing.CubicIn),
                        content.TranslateToAsync(0, Rise, HideLength, Easing.CubicIn));
                }

                await form.Navigation.PopModalAsync(animated: SystemAnimations.AreOn(form)); //Android's slide doesn't follow the setting by itself
            }
            finally
            {
                _isClosing = false;
            }
        }

        //Windows shows and removes a modal with no motion (MAUI ignores "animated" there), so the form's content fades and
        //rises by itself. Android keeps its own slide, and closes without it when the system's animations are off
        private static View? MovingContent(Page form) => OperatingSystem.IsWindows() ? (form as ContentPage)?.Content : null;

        //The form must end up visible whatever happens to the animation, which a close started meanwhile would cancel
        private static async Task ShowAsync(View content)
        {
            try
            {
                await Task.WhenAll(
                    content.FadeToAsync(1, ShowLength, Easing.CubicOut),
                    content.TranslateToAsync(0, 0, ShowLength, Easing.CubicOut));
            }
            finally
            {
                content.Opacity = 1;
                content.TranslationY = 0;
            }
        }
    }
}
