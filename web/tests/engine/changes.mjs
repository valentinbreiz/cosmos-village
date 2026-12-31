// What tests/mutants.mjs changes to see that these tests can fail: [the test that must see it, the class it is in or null, what is there, what comes instead]
export default [
    ["engine-aim", "Engine", "Edge: 3", "Edge: 2"], // how near the edge one points before the camera moves
    ["engine-aim", "Engine", "this.BeginStroke(Village.Engine.StickPointer, area)", "this.BeginStroke(Village.Engine.StickPointer, false)"], // a whole rectangle
    ["engine-aim", "Engine", "Village.Engine.Loose(this.SubmitBuildStroke(stroke));\n        }\n        else if", "}\n        else if"], // a stroke is asked for
    ["engine-aim", "Engine", "depth > most", "depth >= most"], // the first of two as far
    ["engine-aim", "Engine", "-player.TileX, map.width - 1 - player.TileX", "-player.TileX - 1, map.width - player.TileX"], // no further than the map
    ["engine-maps", "Engine", "RowOfKeys: 67108864", "RowOfKeys: 64"], // the rows of keys overlap
    ["engine-walk", "Engine", "TouchDeadzone: 18", "TouchDeadzone: 19"], // the drag that steers
    ["engine-walk", "Engine", "-deltaMs / 90", "-deltaMs / 91"], // the pace of the zoom
    ["engine-walk", "Engine", "< 0.002", "< 0.003"], // when the zoom stops
    ["engine-walk", "Engine", "> 100)", "> 110)"], // how often it is told
    ["engine-walk", "Engine", "* 0.0012", "* 0.0013"], // the wheel
    ["engine-walk", "Engine", "e.deltaY * 33", "e.deltaY * 32"], // lines of the wheel
    ["engine-walk", "Engine", "<= 58", "<= 57"], // the size of the joystick
    ["engine-walk", "Engine", "Math.min(40, timestamp", "Math.min(41, timestamp"], // the longest frame
    ["engine-walk", "Engine", "=== 0 ? 16 :", "=== 0 ? 17 :"], // the first frame
    ["engine-walk", "Engine", "Math.abs(dx) > 3", "Math.abs(dx) > 4"], // how far one snaps
    ["engine-walk", "Engine", "rate / 3.5", "rate / 3.6"], // the pace of the others
    ["engine-walk", "Engine", "+ 80)", "+ 81)"], // the foot of a room
    ["engine-walk", "Engine", "/ 2) - 20", "/ 2) - 21"], // a room that fits
    ["engine-maps", "Engine", "? 0.5 : 0.65", "? 0.5 : 0.66"], // the zoom of a room
    ["engine-walk", "Engine", "Math.min(left, player.StepMs)", "0"], // the time left of a step
    ["engine-walk", "Engine", "directionKey === \"left\" ? 1", "directionKey === \"left\" ? 2"], // the way one looks
    ["engine-walk", "Engine", "< 500", "< 700"], // a click done already
    ["engine-walk", "Engine", "* 0.4)", "* 0.5)"], // a finger at the foot
    ["engine-maps", "Engine", "this._currentMapId = previousMapId;", ""], // a refused door
    ["engine-maps", "Engine", "this._collisionByMap.clear();", ""], // what is forgotten of the ground
    ["engine-maps", "Engine", "(await Transpose.toPromise(this._moveReport));", ""], // nobody waits for the move
    ["engine-maps", "Engine", "n < 16", "n < 15"], // a tile of a door
    ["engine-walk", "Engine", "window.removeEventListener(\"blur\", this._onBlur);", ""], // a listener that stays
    ["engine-walk", "Engine", "OnPlotSelected(this._selectedPlotId", "OnPlotSelected(null"], // a selection that is not told
    ["engine-maps", "Engine", "this._renderCameraX = renderCameraX;", ""], // the state after a whole map
];
