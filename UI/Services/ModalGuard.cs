namespace GuardianAngel.UI.Services
{
    //Opens the add and edit forms one at a time. Without it a fast double tap stacks a second form on the first, and the later
    //save would undo the earlier one
    public static class ModalGuard
    {
        private static bool _isPushing;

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
    }
}
