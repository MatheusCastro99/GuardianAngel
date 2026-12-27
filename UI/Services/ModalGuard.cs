namespace GuardianAngel.UI.Services
{
    //Opens and closes the add and edit forms once each. Without it a fast double tap stacks a second form on the first, and the
    //later save would undo the earlier one; a second close finds no form to pop, which crashes Android
    public static class ModalGuard
    {
        private static bool _isPushing;
        private static bool _isClosing;

        //Builds and pushes the form, unless one is already opening or open. The factory runs only when the form really opens.
        //The flag covers the push while it's in flight; the stack check covers a late second request after it landed
        public static async Task PushOnceAsync(INavigation navigation, Func<Page> createPage)
        {
            if (_isPushing || navigation.ModalStack.Count > 0)
            {
                return;
            }

            _isPushing = true;

            try
            {
                await navigation.PushModalAsync(createPage());
            }
            finally
            {
                _isPushing = false;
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
                await form.Navigation.PopModalAsync();
            }
            finally
            {
                _isClosing = false;
            }
        }
    }
}
