# Map cells and running jobs in the Graphics scene

## Changes

- Each finished cell of the server map (pit, path, water, rock) gains the
  coloured disc the Babylon.js game draws.
- Each running job gains the amber ring and a label with the owner and the
  progress. The label is redrawn only when its text changes.
- `GraphicsWorldView` sends the cells and the jobs, and skips a snapshot whose
  job list did not change.
- The label font gains the percent sign.
- The streaming scenario checks that known cells and a job appear and leave.

## Pending

- The label text and the marks following edited ground have no scenario.
- Not seen on a real GPU, and the cost per frame is not measured.
