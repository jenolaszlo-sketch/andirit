Set-Location D:\projects\Andirit
git add src/Andirit/CodeFreshness.cs src/Andirit/CodeIndexingLifecycle.cs
git -c user.name='jenol' -c user.email='jenolaszlo-sketch@users.noreply.github.com' commit --amend -F scratch-cc\core-msg.txt 2>&1 | Select-Object -Last 1
git rev-parse HEAD
git log --oneline -3