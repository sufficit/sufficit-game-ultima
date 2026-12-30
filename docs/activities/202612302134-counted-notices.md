# Counted, see-through messages

Requested by the user: insisting on an action stacked up to five copies of the same message over the game.

- `NoticeStack` (rules, no browser) keeps the messages on screen. An equal message with the same tone adds to the count
  of the one shown and renews its time. At most five different messages stay.
- `GameNotices` replaces `SUISnackbarHost`. It listens to the same SUI service, so no caller changed. From the second
  time on, the count (`2×`) appears before the message, on the same line.
- `notices.css`: messages, hints, announcements and the new-version notice have a 45% background without blur; the text
  keeps a dark outline. The tone is now a coloured edge.
- Pointer or focus on a message holds it; its full time restarts when it is left.

`NoticeStackChecks` covers the counting and timing. Appearance was not checked in a browser when this was written.
