class DetachedSource : Windows.PresentationSource {
 [Windows.Media.Visual] get_RootVisual() {return $null}
 [void] set_RootVisual([Windows.Media.Visual]$value) {}
 [bool] get_IsDisposed() {return $false}
 [Windows.Media.CompositionTarget] GetCompositionTargetCore() {return $null}
}
function Test-Shortcut($from,[Windows.Input.Key]$key,$page) {
 $control=$root.FindName($from)
 if (!$control.IsEnabled -or !$control.Focusable) {throw "Unavailable key target $from"}
 [Windows.Input.FocusManager]::SetFocusedElement($window,$control)
 $event=[Windows.Input.KeyEventArgs]::new([Windows.Input.Keyboard]::PrimaryDevice,[DetachedSource]::new(),[Environment]::TickCount,$key)
 $event.RoutedEvent=[Windows.Input.Keyboard]::PreviewKeyDownEvent
 $control.RaiseEvent($event)
 $window.Dispatcher.Invoke([Windows.Threading.DispatcherPriority]::Background,[action]{})
 if ($event.Handled -ne ($page -ge 0)) {throw "Unexpected $key handling from $from"}
 if (($root.FindName('Comparison').Visibility -eq 'Visible') -ne ($page -gt 0)) {throw "Wrong view after $key from $from"}
 if ($page -gt 0 -and $root.FindName('Position').Text -ne "Example $page of 2") {throw "Wrong page after $key from $from"}
}
Test-Shortcut Compare Right -1
Invoke-Button $root.FindName('Compare')
Test-Shortcut Back Left 1
Test-Shortcut Next Right 2
Test-Shortcut Theme Right 2
Test-Shortcut Previous Left 1
Test-Shortcut Passages Right 2
Test-Shortcut Previous Escape 0
Invoke-Button $root.FindName('Compare')
Test-Shortcut Back Escape 0
'PASS comparison shortcuts, navigation limits and Escape'
