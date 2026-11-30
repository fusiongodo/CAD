FeatureScript 3112;
import(path : "onshape/std/geometry.fs", version : "3112.0");
// Produktkasten (Konzept, Schlauch 6x12 / 8x14): erzeugt von build.py aus teile/produktkasten.py (Bibliothek ihht/). Nicht von Hand aendern.

// IHHT-Gasmischer – v5 Entwicklungs-Setup: 2 NEMA, Ventilpaare über Zahnräder gekoppelt, Kameraportal, Rahmen 250 mm (generiert). Änderungen bitte per Chat.
// Koordinaten: X = links/rechts, Y = vorne(-)/hinten(+), Z = oben. Y=0: Vorderseite LZQ-Montagewand, Z=0: Unterseite Boden.

function unionAll(context is Context, opId is Id, q is Query)
{
    const bodies = qBodyType(q, BodyType.SOLID);
    if (size(evaluateQuery(context, bodies)) > 1)
        opBoolean(context, opId, { "tools" : bodies, "operationType" : BooleanOperationType.UNION });
}

function cutAll(context is Context, opId is Id, targets is Query, tools is Query)
{
    if (size(evaluateQuery(context, tools)) > 0)
        opBoolean(context, opId, { "tools" : tools, "targets" : qBodyType(targets, BodyType.SOLID), "operationType" : BooleanOperationType.SUBTRACTION });
}

function coneOp(context is Context, id is Id, p0 is Vector, p1 is Vector, r0 is number, r1 is number)
{
    // Kegelstumpf: Profil skizzieren und um die Achse rotieren; Fallback: gestufte Zylinder
    const axisDir = normalize(p1 - p0);
    const len = norm(p1 - p0) / millimeter;
    var refDir = vector(0, 0, 1);
    if (abs(dot(axisDir, refDir)) > 0.9)
        refDir = vector(1, 0, 0);
    const xd = normalize(cross(axisDir, refDir));
    try
    {
        const sk = newSketchOnPlane(context, id + "sk", { "sketchPlane" : plane(p0, cross(axisDir, xd), xd) });
        skLineSegment(sk, "l0", { "start" : vector(0, 0) * millimeter, "end" : vector(r0, 0) * millimeter });
        skLineSegment(sk, "l1", { "start" : vector(r0, 0) * millimeter, "end" : vector(r1, -len) * millimeter });
        skLineSegment(sk, "l2", { "start" : vector(r1, -len) * millimeter, "end" : vector(0, -len) * millimeter });
        skLineSegment(sk, "l3", { "start" : vector(0, -len) * millimeter, "end" : vector(0, 0) * millimeter });
        skSolve(sk);
        opRevolve(context, id + "rev", { "entities" : qSketchRegion(id + "sk"), "axis" : line(p0, axisDir), "angleForward" : 2 * PI * radian });
        opDeleteBodies(context, id + "del", { "entities" : qCreatedBy(id + "sk", EntityType.BODY) });
    }
    catch (e)
    {
        try silent
        {
            opDeleteBodies(context, id + "del2", { "entities" : qCreatedBy(id + "sk", EntityType.BODY) });
        }
        for (var k = 0; k < 8; k += 1)
        {
            fCylinder(context, id + ("fb" ~ toString(k)), { "bottomCenter" : p0 + (p1 - p0) * (k / 8), "topCenter" : p0 + (p1 - p0) * ((k + 1) / 8), "radius" : (r0 + (r1 - r0) * (k + 0.5) / 8) * millimeter });
        }
    }
}

function finishPart(context is Context, q is Query, label is string, c is Color)
{
    const b = qBodyType(q, BodyType.SOLID);
    setProperty(context, { "entities" : b, "propertyType" : PropertyType.NAME, "value" : label });
    setProperty(context, { "entities" : b, "propertyType" : PropertyType.APPEARANCE, "value" : c });
}

function tearOp(context is Context, id is Id, p0 is Vector, p1 is Vector, r is number)
{
    // Waagerechter Kanal mit vollem Tropfenprofil (45°-Flanken bis zur Spitze, kein Dach) -> druckt ohne Support
    fCylinder(context, id + "cyl", { "bottomCenter" : p0, "topCenter" : p1, "radius" : r * millimeter });
    const n = normalize(p1 - p0);
    const len = norm(p1 - p0);
    const xd = normalize(cross(vector(0, 0, 1), n));
    const s2 = r / sqrt(2);
    const w = r * (sqrt(2) - 1);
    try
    {
        const sk = newSketchOnPlane(context, id + "sk", { "sketchPlane" : plane(p0, n, xd) });
        skLineSegment(sk, "a", { "start" : vector(0, 0) * millimeter, "end" : vector(-s2, s2) * millimeter });
        skLineSegment(sk, "b", { "start" : vector(-s2, s2) * millimeter, "end" : vector(0, r * sqrt(2)) * millimeter });
        skLineSegment(sk, "d", { "start" : vector(0, r * sqrt(2)) * millimeter, "end" : vector(s2, s2) * millimeter });
        skLineSegment(sk, "e", { "start" : vector(s2, s2) * millimeter, "end" : vector(0, 0) * millimeter });
        skSolve(sk);
        opExtrude(context, id + "ext", { "entities" : qSketchRegion(id + "sk"), "direction" : n, "endBound" : BoundingType.BLIND, "endDepth" : len });
        opDeleteBodies(context, id + "del", { "entities" : qCreatedBy(id + "sk", EntityType.BODY) });
    }
    catch (e)
    {
        // Fallback: nur runder Kanal
    }
}

function prismOp(context is Context, id is Id, origin is Vector, pts is array, depth is number)
{
    // Polygon [dx, dz] in der XZ-Ebene durch origin, Extrusion um depth in +Y (Zahnradprofil)
    const sk = newSketchOnPlane(context, id + "sk", { "sketchPlane" : plane(origin, vector(0, 1, 0), vector(1, 0, 0)) });   // Skizzen-y zeigt nach -Z
    const n = size(pts);
    for (var i = 0; i < n; i += 1)
    {
        const a = pts[i];
        const b = pts[(i + 1) % n];
        skLineSegment(sk, "l" ~ i, { "start" : vector(a[0], -a[1]) * millimeter, "end" : vector(b[0], -b[1]) * millimeter });
    }
    skSolve(sk);
    opExtrude(context, id + "ext", { "entities" : qSketchRegion(id + "sk"), "direction" : vector(0, 1, 0), "endBound" : BoundingType.BLIND, "endDepth" : depth * millimeter });
    opDeleteBodies(context, id + "del", { "entities" : qCreatedBy(id + "sk", EntityType.BODY) });
}

function prismXOp(context is Context, id is Id, origin is Vector, pts is array, depth is number)
{
    // Polygon [dy, dz] in der YZ-Ebene durch origin, Extrusion um depth in +X (Knotenbleche)
    const sk = newSketchOnPlane(context, id + "sk", { "sketchPlane" : plane(origin, vector(1, 0, 0), vector(0, 1, 0)) });   // Skizzen-y zeigt nach +Z
    const n = size(pts);
    for (var i = 0; i < n; i += 1)
    {
        const a = pts[i];
        const b = pts[(i + 1) % n];
        skLineSegment(sk, "l" ~ i, { "start" : vector(a[0], a[1]) * millimeter, "end" : vector(b[0], b[1]) * millimeter });
    }
    skSolve(sk);
    opExtrude(context, id + "ext", { "entities" : qSketchRegion(id + "sk"), "direction" : vector(1, 0, 0), "endBound" : BoundingType.BLIND, "endDepth" : depth * millimeter });
    opDeleteBodies(context, id + "del", { "entities" : qCreatedBy(id + "sk", EntityType.BODY) });
}

function pgOp(context is Context, id is Id, origin is Vector, ex is Vector, ey is Vector, pts is array, depth is number)
{
    // Polygon [a, b] in der Ebene origin + a*ex + b*ey, Extrusion um depth entlang ex x ey (gedrehte Prismen, Kastenteile)
    const n = cross(ex, ey);
    const sk = newSketchOnPlane(context, id + "sk", { "sketchPlane" : plane(origin, n, ex) });   // Skizzen-y = n x ex = ey
    const k = size(pts);
    for (var i = 0; i < k; i += 1)
    {
        const a = pts[i];
        const b = pts[(i + 1) % k];
        skLineSegment(sk, "l" ~ i, { "start" : vector(a[0], a[1]) * millimeter, "end" : vector(b[0], b[1]) * millimeter });
    }
    skSolve(sk);
    opExtrude(context, id + "ext", { "entities" : qSketchRegion(id + "sk"), "direction" : n, "endBound" : BoundingType.BLIND, "endDepth" : depth * millimeter });
    opDeleteBodies(context, id + "del", { "entities" : qCreatedBy(id + "sk", EntityType.BODY) });
}

function pk_pkWanne(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkWanne_a0";
    pgOp(context, A0 + "s0", vector(0, 0, 0) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[123, 74.5], [122.846, 76.061], [122.391, 77.561], [121.652, 78.945], [120.657, 80.157], [119.445, 81.152], [118.061, 81.891], [116.561, 82.346], [115, 82.5], [-115, 82.5], [-116.561, 82.346], [-118.061, 81.891], [-119.445, 81.152], [-120.657, 80.157], [-121.652, 78.945], [-122.391, 77.561], [-122.846, 76.061], [-123, 74.5], [-123, -74.5], [-122.846, -76.061], [-122.391, -77.561], [-121.652, -78.945], [-120.657, -80.157], [-119.445, -81.152], [-118.061, -81.891], [-116.561, -82.346], [-115, -82.5], [115, -82.5], [116.561, -82.346], [118.061, -81.891], [119.445, -81.152], [120.657, -80.157], [121.652, -78.945], [122.391, -77.561], [122.846, -76.061], [123, -74.5]], 155);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkWanne_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkWanne_c1";
    pgOp(context, C1 + "o0", vector(0, 0, 2.4) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[120.6, 74.5], [120.492, 75.593], [120.174, 76.643], [119.656, 77.611], [118.96, 78.46], [118.111, 79.156], [117.143, 79.674], [116.093, 79.992], [115, 80.1], [-115, 80.1], [-116.093, 79.992], [-117.143, 79.674], [-118.111, 79.156], [-118.96, 78.46], [-119.656, 77.611], [-120.174, 76.643], [-120.492, 75.593], [-120.6, 74.5], [-120.6, -74.5], [-120.492, -75.593], [-120.174, -76.643], [-119.656, -77.611], [-118.96, -78.46], [-118.111, -79.156], [-117.143, -79.674], [-116.093, -79.992], [-115, -80.1], [115, -80.1], [116.093, -79.992], [117.143, -79.674], [118.111, -79.156], [118.96, -78.46], [119.656, -77.611], [120.174, -76.643], [120.492, -75.593], [120.6, -74.5]], 146.61);
    pgOp(context, C1 + "o1", vector(0, 0, 149) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[113.6, 72.6], [113.59, 72.698], [113.562, 72.791], [113.516, 72.878], [113.454, 72.954], [113.378, 73.016], [113.291, 73.062], [113.198, 73.09], [113.1, 73.1], [-113.1, 73.1], [-113.198, 73.09], [-113.291, 73.062], [-113.378, 73.016], [-113.454, 72.954], [-113.516, 72.878], [-113.562, 72.791], [-113.59, 72.698], [-113.6, 72.6], [-113.6, -72.6], [-113.59, -72.698], [-113.562, -72.791], [-113.516, -72.878], [-113.454, -72.954], [-113.378, -73.016], [-113.291, -73.062], [-113.198, -73.09], [-113.1, -73.1], [113.1, -73.1], [113.198, -73.09], [113.291, -73.062], [113.378, -73.016], [113.454, -72.954], [113.516, -72.878], [113.562, -72.791], [113.59, -72.698], [113.6, -72.6]], 7);
    pgOp(context, C1 + "o2", vector(-120.6, 0, 0) * millimeter, vector(0, 1, 0), vector(0, 0, 1), [[-73.1, 149], [-80.1, 149], [-73.1, 156]], 241.2);
    pgOp(context, C1 + "o3", vector(0, 80.1, 0) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-113.6, 149], [-120.6, 149], [-113.6, 156]], 160.2);
    pgOp(context, C1 + "o4", vector(-120.6, 0, 0) * millimeter, vector(0, 1, 0), vector(0, 0, 1), [[73.1, 149], [80.1, 149], [73.1, 156]], 241.2);
    pgOp(context, C1 + "o5", vector(0, 80.1, 0) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[113.6, 149], [120.6, 149], [113.6, 156]], 160.2);
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkWanne_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "pkWanne_a2";
    fCylinder(context, A2 + "s0", { "bottomCenter" : vector(-116.6, -76.1, 1.9) * millimeter, "topCenter" : vector(-116.6, -76.1, 155) * millimeter, "radius" : 6.5 * millimeter });
    fCylinder(context, A2 + "s1", { "bottomCenter" : vector(-116.6, 76.1, 1.9) * millimeter, "topCenter" : vector(-116.6, 76.1, 155) * millimeter, "radius" : 6.5 * millimeter });
    fCylinder(context, A2 + "s2", { "bottomCenter" : vector(116.6, -76.1, 1.9) * millimeter, "topCenter" : vector(116.6, -76.1, 155) * millimeter, "radius" : 6.5 * millimeter });
    fCylinder(context, A2 + "s3", { "bottomCenter" : vector(116.6, 76.1, 1.9) * millimeter, "topCenter" : vector(116.6, 76.1, 155) * millimeter, "radius" : 6.5 * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "pkWanne_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 3";
    const C3 = id + "pkWanne_c3";
    fCuboid(context, C3 + "o0", { "corner1" : vector(123, -87.5, -1) * millimeter, "corner2" : vector(128, 87.5, 156) * millimeter });
    fCuboid(context, C3 + "o1", { "corner1" : vector(-128, -87.5, -1) * millimeter, "corner2" : vector(-123, 87.5, 156) * millimeter });
    fCuboid(context, C3 + "o2", { "corner1" : vector(-128, 82.5, -1) * millimeter, "corner2" : vector(128, 87.5, 156) * millimeter });
    fCuboid(context, C3 + "o3", { "corner1" : vector(-128, -87.5, -1) * millimeter, "corner2" : vector(128, -82.5, 156) * millimeter });
    pgOp(context, C3 + "o4", vector(0, 0, -1) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[-123, -82.5], [-123, -74.5], [-122.846, -76.061], [-122.391, -77.561], [-121.652, -78.945], [-120.657, -80.157], [-119.445, -81.152], [-118.061, -81.891], [-116.561, -82.346], [-115, -82.5]], 157);
    pgOp(context, C3 + "o5", vector(0, 0, -1) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[-123, 82.5], [-123, 74.5], [-122.846, 76.061], [-122.391, 77.561], [-121.652, 78.945], [-120.657, 80.157], [-119.445, 81.152], [-118.061, 81.891], [-116.561, 82.346], [-115, 82.5]], 157);
    pgOp(context, C3 + "o6", vector(0, 0, -1) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[123, -82.5], [123, -74.5], [122.846, -76.061], [122.391, -77.561], [121.652, -78.945], [120.657, -80.157], [119.445, -81.152], [118.061, -81.891], [116.561, -82.346], [115, -82.5]], 157);
    pgOp(context, C3 + "o7", vector(0, 0, -1) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[123, 82.5], [123, 74.5], [122.846, 76.061], [122.391, 77.561], [121.652, 78.945], [120.657, 80.157], [119.445, 81.152], [118.061, 81.891], [116.561, 82.346], [115, 82.5]], 157);
    fCylinder(context, C3 + "o8", { "bottomCenter" : vector(-116.6, -76.1, 139) * millimeter, "topCenter" : vector(-116.6, -76.1, 156) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C3 + "o9", { "bottomCenter" : vector(-116.6, 76.1, 139) * millimeter, "topCenter" : vector(-116.6, 76.1, 156) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C3 + "o10", { "bottomCenter" : vector(116.6, -76.1, 139) * millimeter, "topCenter" : vector(116.6, -76.1, 156) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C3 + "o11", { "bottomCenter" : vector(116.6, 76.1, 139) * millimeter, "topCenter" : vector(116.6, 76.1, 156) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C3 + "o12", { "bottomCenter" : vector(-115, -65, -1) * millimeter, "topCenter" : vector(-115, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o13", { "bottomCenter" : vector(-115, -55, -1) * millimeter, "topCenter" : vector(-115, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o14", { "bottomCenter" : vector(-115, -45, -1) * millimeter, "topCenter" : vector(-115, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o15", { "bottomCenter" : vector(-115, -35, -1) * millimeter, "topCenter" : vector(-115, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o16", { "bottomCenter" : vector(-115, -25, -1) * millimeter, "topCenter" : vector(-115, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o17", { "bottomCenter" : vector(-115, -15, -1) * millimeter, "topCenter" : vector(-115, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o18", { "bottomCenter" : vector(-115, -5, -1) * millimeter, "topCenter" : vector(-115, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o19", { "bottomCenter" : vector(-115, 5, -1) * millimeter, "topCenter" : vector(-115, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o20", { "bottomCenter" : vector(-115, 15, -1) * millimeter, "topCenter" : vector(-115, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o21", { "bottomCenter" : vector(-115, 25, -1) * millimeter, "topCenter" : vector(-115, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o22", { "bottomCenter" : vector(-115, 35, -1) * millimeter, "topCenter" : vector(-115, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o23", { "bottomCenter" : vector(-115, 45, -1) * millimeter, "topCenter" : vector(-115, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o24", { "bottomCenter" : vector(-115, 55, -1) * millimeter, "topCenter" : vector(-115, 55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o25", { "bottomCenter" : vector(-115, 65, -1) * millimeter, "topCenter" : vector(-115, 65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o26", { "bottomCenter" : vector(-105, -75, -1) * millimeter, "topCenter" : vector(-105, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o27", { "bottomCenter" : vector(-105, -65, -1) * millimeter, "topCenter" : vector(-105, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o28", { "bottomCenter" : vector(-105, -55, -1) * millimeter, "topCenter" : vector(-105, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o29", { "bottomCenter" : vector(-105, -45, -1) * millimeter, "topCenter" : vector(-105, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o30", { "bottomCenter" : vector(-105, -35, -1) * millimeter, "topCenter" : vector(-105, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o31", { "bottomCenter" : vector(-105, -25, -1) * millimeter, "topCenter" : vector(-105, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o32", { "bottomCenter" : vector(-105, -15, -1) * millimeter, "topCenter" : vector(-105, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o33", { "bottomCenter" : vector(-105, -5, -1) * millimeter, "topCenter" : vector(-105, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o34", { "bottomCenter" : vector(-105, 5, -1) * millimeter, "topCenter" : vector(-105, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o35", { "bottomCenter" : vector(-105, 15, -1) * millimeter, "topCenter" : vector(-105, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o36", { "bottomCenter" : vector(-105, 25, -1) * millimeter, "topCenter" : vector(-105, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o37", { "bottomCenter" : vector(-105, 35, -1) * millimeter, "topCenter" : vector(-105, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o38", { "bottomCenter" : vector(-105, 45, -1) * millimeter, "topCenter" : vector(-105, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o39", { "bottomCenter" : vector(-105, 55, -1) * millimeter, "topCenter" : vector(-105, 55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o40", { "bottomCenter" : vector(-105, 65, -1) * millimeter, "topCenter" : vector(-105, 65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o41", { "bottomCenter" : vector(-105, 75, -1) * millimeter, "topCenter" : vector(-105, 75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o42", { "bottomCenter" : vector(-95, -75, -1) * millimeter, "topCenter" : vector(-95, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o43", { "bottomCenter" : vector(-95, -65, -1) * millimeter, "topCenter" : vector(-95, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o44", { "bottomCenter" : vector(-95, -55, -1) * millimeter, "topCenter" : vector(-95, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o45", { "bottomCenter" : vector(-95, -45, -1) * millimeter, "topCenter" : vector(-95, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o46", { "bottomCenter" : vector(-95, -35, -1) * millimeter, "topCenter" : vector(-95, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o47", { "bottomCenter" : vector(-95, -25, -1) * millimeter, "topCenter" : vector(-95, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o48", { "bottomCenter" : vector(-95, -15, -1) * millimeter, "topCenter" : vector(-95, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o49", { "bottomCenter" : vector(-95, -5, -1) * millimeter, "topCenter" : vector(-95, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o50", { "bottomCenter" : vector(-95, 5, -1) * millimeter, "topCenter" : vector(-95, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o51", { "bottomCenter" : vector(-95, 15, -1) * millimeter, "topCenter" : vector(-95, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o52", { "bottomCenter" : vector(-95, 25, -1) * millimeter, "topCenter" : vector(-95, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o53", { "bottomCenter" : vector(-95, 35, -1) * millimeter, "topCenter" : vector(-95, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o54", { "bottomCenter" : vector(-95, 45, -1) * millimeter, "topCenter" : vector(-95, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o55", { "bottomCenter" : vector(-95, 55, -1) * millimeter, "topCenter" : vector(-95, 55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o56", { "bottomCenter" : vector(-95, 65, -1) * millimeter, "topCenter" : vector(-95, 65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o57", { "bottomCenter" : vector(-95, 75, -1) * millimeter, "topCenter" : vector(-95, 75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o58", { "bottomCenter" : vector(-85, -75, -1) * millimeter, "topCenter" : vector(-85, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o59", { "bottomCenter" : vector(-85, -65, -1) * millimeter, "topCenter" : vector(-85, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o60", { "bottomCenter" : vector(-85, -55, -1) * millimeter, "topCenter" : vector(-85, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o61", { "bottomCenter" : vector(-85, -45, -1) * millimeter, "topCenter" : vector(-85, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o62", { "bottomCenter" : vector(-85, -35, -1) * millimeter, "topCenter" : vector(-85, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o63", { "bottomCenter" : vector(-85, -25, -1) * millimeter, "topCenter" : vector(-85, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o64", { "bottomCenter" : vector(-85, -15, -1) * millimeter, "topCenter" : vector(-85, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o65", { "bottomCenter" : vector(-85, -5, -1) * millimeter, "topCenter" : vector(-85, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o66", { "bottomCenter" : vector(-85, 5, -1) * millimeter, "topCenter" : vector(-85, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o67", { "bottomCenter" : vector(-85, 15, -1) * millimeter, "topCenter" : vector(-85, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o68", { "bottomCenter" : vector(-85, 25, -1) * millimeter, "topCenter" : vector(-85, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o69", { "bottomCenter" : vector(-85, 35, -1) * millimeter, "topCenter" : vector(-85, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o70", { "bottomCenter" : vector(-85, 45, -1) * millimeter, "topCenter" : vector(-85, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o71", { "bottomCenter" : vector(-85, 55, -1) * millimeter, "topCenter" : vector(-85, 55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o72", { "bottomCenter" : vector(-85, 65, -1) * millimeter, "topCenter" : vector(-85, 65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o73", { "bottomCenter" : vector(-85, 75, -1) * millimeter, "topCenter" : vector(-85, 75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o74", { "bottomCenter" : vector(-75, -75, -1) * millimeter, "topCenter" : vector(-75, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o75", { "bottomCenter" : vector(-75, -65, -1) * millimeter, "topCenter" : vector(-75, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o76", { "bottomCenter" : vector(-75, -55, -1) * millimeter, "topCenter" : vector(-75, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o77", { "bottomCenter" : vector(-75, -45, -1) * millimeter, "topCenter" : vector(-75, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o78", { "bottomCenter" : vector(-75, -35, -1) * millimeter, "topCenter" : vector(-75, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o79", { "bottomCenter" : vector(-75, -25, -1) * millimeter, "topCenter" : vector(-75, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o80", { "bottomCenter" : vector(-75, -15, -1) * millimeter, "topCenter" : vector(-75, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o81", { "bottomCenter" : vector(-75, -5, -1) * millimeter, "topCenter" : vector(-75, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o82", { "bottomCenter" : vector(-75, 5, -1) * millimeter, "topCenter" : vector(-75, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o83", { "bottomCenter" : vector(-75, 15, -1) * millimeter, "topCenter" : vector(-75, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o84", { "bottomCenter" : vector(-75, 25, -1) * millimeter, "topCenter" : vector(-75, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o85", { "bottomCenter" : vector(-75, 35, -1) * millimeter, "topCenter" : vector(-75, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o86", { "bottomCenter" : vector(-75, 45, -1) * millimeter, "topCenter" : vector(-75, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o87", { "bottomCenter" : vector(-75, 55, -1) * millimeter, "topCenter" : vector(-75, 55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o88", { "bottomCenter" : vector(-75, 65, -1) * millimeter, "topCenter" : vector(-75, 65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o89", { "bottomCenter" : vector(-75, 75, -1) * millimeter, "topCenter" : vector(-75, 75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o90", { "bottomCenter" : vector(-65, -75, -1) * millimeter, "topCenter" : vector(-65, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o91", { "bottomCenter" : vector(-65, -65, -1) * millimeter, "topCenter" : vector(-65, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o92", { "bottomCenter" : vector(-65, -55, -1) * millimeter, "topCenter" : vector(-65, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o93", { "bottomCenter" : vector(-65, -45, -1) * millimeter, "topCenter" : vector(-65, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o94", { "bottomCenter" : vector(-65, -35, -1) * millimeter, "topCenter" : vector(-65, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o95", { "bottomCenter" : vector(-65, -25, -1) * millimeter, "topCenter" : vector(-65, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o96", { "bottomCenter" : vector(-65, -15, -1) * millimeter, "topCenter" : vector(-65, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o97", { "bottomCenter" : vector(-65, -5, -1) * millimeter, "topCenter" : vector(-65, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o98", { "bottomCenter" : vector(-65, 5, -1) * millimeter, "topCenter" : vector(-65, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o99", { "bottomCenter" : vector(-65, 15, -1) * millimeter, "topCenter" : vector(-65, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o100", { "bottomCenter" : vector(-65, 25, -1) * millimeter, "topCenter" : vector(-65, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o101", { "bottomCenter" : vector(-65, 35, -1) * millimeter, "topCenter" : vector(-65, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o102", { "bottomCenter" : vector(-65, 45, -1) * millimeter, "topCenter" : vector(-65, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o103", { "bottomCenter" : vector(-65, 55, -1) * millimeter, "topCenter" : vector(-65, 55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o104", { "bottomCenter" : vector(-65, 65, -1) * millimeter, "topCenter" : vector(-65, 65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o105", { "bottomCenter" : vector(-65, 75, -1) * millimeter, "topCenter" : vector(-65, 75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o106", { "bottomCenter" : vector(-55, -75, -1) * millimeter, "topCenter" : vector(-55, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o107", { "bottomCenter" : vector(-55, -65, -1) * millimeter, "topCenter" : vector(-55, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o108", { "bottomCenter" : vector(-55, -55, -1) * millimeter, "topCenter" : vector(-55, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o109", { "bottomCenter" : vector(-55, -45, -1) * millimeter, "topCenter" : vector(-55, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o110", { "bottomCenter" : vector(-55, -35, -1) * millimeter, "topCenter" : vector(-55, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o111", { "bottomCenter" : vector(-55, -25, -1) * millimeter, "topCenter" : vector(-55, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o112", { "bottomCenter" : vector(-55, -15, -1) * millimeter, "topCenter" : vector(-55, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o113", { "bottomCenter" : vector(-55, -5, -1) * millimeter, "topCenter" : vector(-55, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o114", { "bottomCenter" : vector(-55, 5, -1) * millimeter, "topCenter" : vector(-55, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o115", { "bottomCenter" : vector(-55, 15, -1) * millimeter, "topCenter" : vector(-55, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o116", { "bottomCenter" : vector(-55, 25, -1) * millimeter, "topCenter" : vector(-55, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o117", { "bottomCenter" : vector(-55, 35, -1) * millimeter, "topCenter" : vector(-55, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o118", { "bottomCenter" : vector(-55, 45, -1) * millimeter, "topCenter" : vector(-55, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o119", { "bottomCenter" : vector(-55, 55, -1) * millimeter, "topCenter" : vector(-55, 55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o120", { "bottomCenter" : vector(-55, 65, -1) * millimeter, "topCenter" : vector(-55, 65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o121", { "bottomCenter" : vector(-55, 75, -1) * millimeter, "topCenter" : vector(-55, 75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o122", { "bottomCenter" : vector(-45, -75, -1) * millimeter, "topCenter" : vector(-45, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o123", { "bottomCenter" : vector(-45, -65, -1) * millimeter, "topCenter" : vector(-45, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o124", { "bottomCenter" : vector(-45, -55, -1) * millimeter, "topCenter" : vector(-45, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o125", { "bottomCenter" : vector(-45, -45, -1) * millimeter, "topCenter" : vector(-45, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o126", { "bottomCenter" : vector(-45, -35, -1) * millimeter, "topCenter" : vector(-45, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o127", { "bottomCenter" : vector(-45, -25, -1) * millimeter, "topCenter" : vector(-45, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o128", { "bottomCenter" : vector(-45, -15, -1) * millimeter, "topCenter" : vector(-45, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o129", { "bottomCenter" : vector(-45, -5, -1) * millimeter, "topCenter" : vector(-45, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o130", { "bottomCenter" : vector(-45, 5, -1) * millimeter, "topCenter" : vector(-45, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o131", { "bottomCenter" : vector(-45, 15, -1) * millimeter, "topCenter" : vector(-45, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o132", { "bottomCenter" : vector(-45, 25, -1) * millimeter, "topCenter" : vector(-45, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o133", { "bottomCenter" : vector(-45, 35, -1) * millimeter, "topCenter" : vector(-45, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o134", { "bottomCenter" : vector(-45, 45, -1) * millimeter, "topCenter" : vector(-45, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o135", { "bottomCenter" : vector(-45, 55, -1) * millimeter, "topCenter" : vector(-45, 55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o136", { "bottomCenter" : vector(-45, 65, -1) * millimeter, "topCenter" : vector(-45, 65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o137", { "bottomCenter" : vector(-45, 75, -1) * millimeter, "topCenter" : vector(-45, 75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o138", { "bottomCenter" : vector(-35, -75, -1) * millimeter, "topCenter" : vector(-35, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o139", { "bottomCenter" : vector(-35, -65, -1) * millimeter, "topCenter" : vector(-35, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o140", { "bottomCenter" : vector(-35, -55, -1) * millimeter, "topCenter" : vector(-35, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o141", { "bottomCenter" : vector(-35, -45, -1) * millimeter, "topCenter" : vector(-35, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o142", { "bottomCenter" : vector(-35, -35, -1) * millimeter, "topCenter" : vector(-35, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o143", { "bottomCenter" : vector(-35, -25, -1) * millimeter, "topCenter" : vector(-35, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o144", { "bottomCenter" : vector(-35, -15, -1) * millimeter, "topCenter" : vector(-35, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o145", { "bottomCenter" : vector(-35, -5, -1) * millimeter, "topCenter" : vector(-35, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o146", { "bottomCenter" : vector(-35, 5, -1) * millimeter, "topCenter" : vector(-35, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o147", { "bottomCenter" : vector(-35, 15, -1) * millimeter, "topCenter" : vector(-35, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o148", { "bottomCenter" : vector(-35, 25, -1) * millimeter, "topCenter" : vector(-35, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o149", { "bottomCenter" : vector(-35, 35, -1) * millimeter, "topCenter" : vector(-35, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o150", { "bottomCenter" : vector(-35, 45, -1) * millimeter, "topCenter" : vector(-35, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o151", { "bottomCenter" : vector(-35, 55, -1) * millimeter, "topCenter" : vector(-35, 55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o152", { "bottomCenter" : vector(-35, 65, -1) * millimeter, "topCenter" : vector(-35, 65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o153", { "bottomCenter" : vector(-35, 75, -1) * millimeter, "topCenter" : vector(-35, 75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o154", { "bottomCenter" : vector(-25, -75, -1) * millimeter, "topCenter" : vector(-25, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o155", { "bottomCenter" : vector(-25, -65, -1) * millimeter, "topCenter" : vector(-25, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o156", { "bottomCenter" : vector(-25, -55, -1) * millimeter, "topCenter" : vector(-25, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o157", { "bottomCenter" : vector(-25, -45, -1) * millimeter, "topCenter" : vector(-25, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o158", { "bottomCenter" : vector(-25, -35, -1) * millimeter, "topCenter" : vector(-25, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o159", { "bottomCenter" : vector(-25, -25, -1) * millimeter, "topCenter" : vector(-25, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o160", { "bottomCenter" : vector(-25, -15, -1) * millimeter, "topCenter" : vector(-25, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o161", { "bottomCenter" : vector(-25, -5, -1) * millimeter, "topCenter" : vector(-25, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o162", { "bottomCenter" : vector(-25, 5, -1) * millimeter, "topCenter" : vector(-25, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o163", { "bottomCenter" : vector(-25, 15, -1) * millimeter, "topCenter" : vector(-25, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o164", { "bottomCenter" : vector(-25, 25, -1) * millimeter, "topCenter" : vector(-25, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o165", { "bottomCenter" : vector(-25, 35, -1) * millimeter, "topCenter" : vector(-25, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o166", { "bottomCenter" : vector(-25, 45, -1) * millimeter, "topCenter" : vector(-25, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o167", { "bottomCenter" : vector(-25, 55, -1) * millimeter, "topCenter" : vector(-25, 55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o168", { "bottomCenter" : vector(-25, 65, -1) * millimeter, "topCenter" : vector(-25, 65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o169", { "bottomCenter" : vector(-25, 75, -1) * millimeter, "topCenter" : vector(-25, 75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o170", { "bottomCenter" : vector(-15, -75, -1) * millimeter, "topCenter" : vector(-15, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o171", { "bottomCenter" : vector(-15, -65, -1) * millimeter, "topCenter" : vector(-15, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o172", { "bottomCenter" : vector(-15, -55, -1) * millimeter, "topCenter" : vector(-15, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o173", { "bottomCenter" : vector(-15, -45, -1) * millimeter, "topCenter" : vector(-15, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o174", { "bottomCenter" : vector(-15, -35, -1) * millimeter, "topCenter" : vector(-15, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o175", { "bottomCenter" : vector(-15, -25, -1) * millimeter, "topCenter" : vector(-15, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o176", { "bottomCenter" : vector(-15, -15, -1) * millimeter, "topCenter" : vector(-15, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o177", { "bottomCenter" : vector(-15, -5, -1) * millimeter, "topCenter" : vector(-15, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o178", { "bottomCenter" : vector(-15, 5, -1) * millimeter, "topCenter" : vector(-15, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o179", { "bottomCenter" : vector(-15, 15, -1) * millimeter, "topCenter" : vector(-15, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o180", { "bottomCenter" : vector(-15, 25, -1) * millimeter, "topCenter" : vector(-15, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o181", { "bottomCenter" : vector(-15, 35, -1) * millimeter, "topCenter" : vector(-15, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o182", { "bottomCenter" : vector(-15, 45, -1) * millimeter, "topCenter" : vector(-15, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o183", { "bottomCenter" : vector(-15, 55, -1) * millimeter, "topCenter" : vector(-15, 55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o184", { "bottomCenter" : vector(-15, 65, -1) * millimeter, "topCenter" : vector(-15, 65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o185", { "bottomCenter" : vector(-15, 75, -1) * millimeter, "topCenter" : vector(-15, 75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o186", { "bottomCenter" : vector(-5, -75, -1) * millimeter, "topCenter" : vector(-5, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o187", { "bottomCenter" : vector(-5, -65, -1) * millimeter, "topCenter" : vector(-5, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o188", { "bottomCenter" : vector(-5, -55, -1) * millimeter, "topCenter" : vector(-5, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o189", { "bottomCenter" : vector(-5, -45, -1) * millimeter, "topCenter" : vector(-5, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o190", { "bottomCenter" : vector(-5, -35, -1) * millimeter, "topCenter" : vector(-5, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o191", { "bottomCenter" : vector(-5, -25, -1) * millimeter, "topCenter" : vector(-5, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o192", { "bottomCenter" : vector(-5, -15, -1) * millimeter, "topCenter" : vector(-5, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o193", { "bottomCenter" : vector(-5, -5, -1) * millimeter, "topCenter" : vector(-5, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o194", { "bottomCenter" : vector(-5, 5, -1) * millimeter, "topCenter" : vector(-5, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o195", { "bottomCenter" : vector(-5, 15, -1) * millimeter, "topCenter" : vector(-5, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o196", { "bottomCenter" : vector(-5, 25, -1) * millimeter, "topCenter" : vector(-5, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o197", { "bottomCenter" : vector(-5, 35, -1) * millimeter, "topCenter" : vector(-5, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o198", { "bottomCenter" : vector(-5, 45, -1) * millimeter, "topCenter" : vector(-5, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o199", { "bottomCenter" : vector(-5, 55, -1) * millimeter, "topCenter" : vector(-5, 55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o200", { "bottomCenter" : vector(-5, 65, -1) * millimeter, "topCenter" : vector(-5, 65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o201", { "bottomCenter" : vector(-5, 75, -1) * millimeter, "topCenter" : vector(-5, 75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o202", { "bottomCenter" : vector(5, -75, -1) * millimeter, "topCenter" : vector(5, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o203", { "bottomCenter" : vector(5, -65, -1) * millimeter, "topCenter" : vector(5, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o204", { "bottomCenter" : vector(5, -55, -1) * millimeter, "topCenter" : vector(5, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o205", { "bottomCenter" : vector(5, -45, -1) * millimeter, "topCenter" : vector(5, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o206", { "bottomCenter" : vector(5, -35, -1) * millimeter, "topCenter" : vector(5, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o207", { "bottomCenter" : vector(5, -25, -1) * millimeter, "topCenter" : vector(5, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o208", { "bottomCenter" : vector(5, -15, -1) * millimeter, "topCenter" : vector(5, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o209", { "bottomCenter" : vector(5, -5, -1) * millimeter, "topCenter" : vector(5, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o210", { "bottomCenter" : vector(5, 5, -1) * millimeter, "topCenter" : vector(5, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o211", { "bottomCenter" : vector(5, 15, -1) * millimeter, "topCenter" : vector(5, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o212", { "bottomCenter" : vector(5, 25, -1) * millimeter, "topCenter" : vector(5, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o213", { "bottomCenter" : vector(5, 35, -1) * millimeter, "topCenter" : vector(5, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o214", { "bottomCenter" : vector(5, 45, -1) * millimeter, "topCenter" : vector(5, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o215", { "bottomCenter" : vector(5, 55, -1) * millimeter, "topCenter" : vector(5, 55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o216", { "bottomCenter" : vector(5, 65, -1) * millimeter, "topCenter" : vector(5, 65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o217", { "bottomCenter" : vector(5, 75, -1) * millimeter, "topCenter" : vector(5, 75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o218", { "bottomCenter" : vector(15, -75, -1) * millimeter, "topCenter" : vector(15, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o219", { "bottomCenter" : vector(15, -65, -1) * millimeter, "topCenter" : vector(15, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o220", { "bottomCenter" : vector(15, -55, -1) * millimeter, "topCenter" : vector(15, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o221", { "bottomCenter" : vector(15, -45, -1) * millimeter, "topCenter" : vector(15, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o222", { "bottomCenter" : vector(15, -35, -1) * millimeter, "topCenter" : vector(15, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o223", { "bottomCenter" : vector(15, -25, -1) * millimeter, "topCenter" : vector(15, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o224", { "bottomCenter" : vector(15, -15, -1) * millimeter, "topCenter" : vector(15, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o225", { "bottomCenter" : vector(15, -5, -1) * millimeter, "topCenter" : vector(15, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o226", { "bottomCenter" : vector(15, 5, -1) * millimeter, "topCenter" : vector(15, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o227", { "bottomCenter" : vector(15, 15, -1) * millimeter, "topCenter" : vector(15, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o228", { "bottomCenter" : vector(15, 25, -1) * millimeter, "topCenter" : vector(15, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o229", { "bottomCenter" : vector(15, 35, -1) * millimeter, "topCenter" : vector(15, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o230", { "bottomCenter" : vector(15, 45, -1) * millimeter, "topCenter" : vector(15, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o231", { "bottomCenter" : vector(15, 55, -1) * millimeter, "topCenter" : vector(15, 55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o232", { "bottomCenter" : vector(15, 65, -1) * millimeter, "topCenter" : vector(15, 65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o233", { "bottomCenter" : vector(15, 75, -1) * millimeter, "topCenter" : vector(15, 75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o234", { "bottomCenter" : vector(25, -75, -1) * millimeter, "topCenter" : vector(25, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o235", { "bottomCenter" : vector(25, -65, -1) * millimeter, "topCenter" : vector(25, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o236", { "bottomCenter" : vector(25, -55, -1) * millimeter, "topCenter" : vector(25, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o237", { "bottomCenter" : vector(25, -45, -1) * millimeter, "topCenter" : vector(25, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o238", { "bottomCenter" : vector(25, -35, -1) * millimeter, "topCenter" : vector(25, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o239", { "bottomCenter" : vector(25, -25, -1) * millimeter, "topCenter" : vector(25, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o240", { "bottomCenter" : vector(25, -15, -1) * millimeter, "topCenter" : vector(25, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o241", { "bottomCenter" : vector(25, -5, -1) * millimeter, "topCenter" : vector(25, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o242", { "bottomCenter" : vector(25, 5, -1) * millimeter, "topCenter" : vector(25, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o243", { "bottomCenter" : vector(25, 15, -1) * millimeter, "topCenter" : vector(25, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o244", { "bottomCenter" : vector(25, 25, -1) * millimeter, "topCenter" : vector(25, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o245", { "bottomCenter" : vector(25, 35, -1) * millimeter, "topCenter" : vector(25, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o246", { "bottomCenter" : vector(25, 45, -1) * millimeter, "topCenter" : vector(25, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o247", { "bottomCenter" : vector(25, 55, -1) * millimeter, "topCenter" : vector(25, 55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o248", { "bottomCenter" : vector(25, 65, -1) * millimeter, "topCenter" : vector(25, 65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o249", { "bottomCenter" : vector(25, 75, -1) * millimeter, "topCenter" : vector(25, 75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o250", { "bottomCenter" : vector(35, -75, -1) * millimeter, "topCenter" : vector(35, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o251", { "bottomCenter" : vector(35, -65, -1) * millimeter, "topCenter" : vector(35, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o252", { "bottomCenter" : vector(35, -55, -1) * millimeter, "topCenter" : vector(35, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o253", { "bottomCenter" : vector(35, -45, -1) * millimeter, "topCenter" : vector(35, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o254", { "bottomCenter" : vector(35, -35, -1) * millimeter, "topCenter" : vector(35, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o255", { "bottomCenter" : vector(35, -25, -1) * millimeter, "topCenter" : vector(35, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o256", { "bottomCenter" : vector(35, -15, -1) * millimeter, "topCenter" : vector(35, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o257", { "bottomCenter" : vector(35, -5, -1) * millimeter, "topCenter" : vector(35, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o258", { "bottomCenter" : vector(35, 5, -1) * millimeter, "topCenter" : vector(35, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o259", { "bottomCenter" : vector(35, 15, -1) * millimeter, "topCenter" : vector(35, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o260", { "bottomCenter" : vector(35, 25, -1) * millimeter, "topCenter" : vector(35, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o261", { "bottomCenter" : vector(35, 35, -1) * millimeter, "topCenter" : vector(35, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o262", { "bottomCenter" : vector(35, 45, -1) * millimeter, "topCenter" : vector(35, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o263", { "bottomCenter" : vector(35, 55, -1) * millimeter, "topCenter" : vector(35, 55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o264", { "bottomCenter" : vector(35, 65, -1) * millimeter, "topCenter" : vector(35, 65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o265", { "bottomCenter" : vector(35, 75, -1) * millimeter, "topCenter" : vector(35, 75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o266", { "bottomCenter" : vector(45, -75, -1) * millimeter, "topCenter" : vector(45, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o267", { "bottomCenter" : vector(45, -65, -1) * millimeter, "topCenter" : vector(45, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o268", { "bottomCenter" : vector(45, -55, -1) * millimeter, "topCenter" : vector(45, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o269", { "bottomCenter" : vector(45, -45, -1) * millimeter, "topCenter" : vector(45, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o270", { "bottomCenter" : vector(45, -35, -1) * millimeter, "topCenter" : vector(45, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o271", { "bottomCenter" : vector(45, -25, -1) * millimeter, "topCenter" : vector(45, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o272", { "bottomCenter" : vector(45, -15, -1) * millimeter, "topCenter" : vector(45, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o273", { "bottomCenter" : vector(45, -5, -1) * millimeter, "topCenter" : vector(45, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o274", { "bottomCenter" : vector(45, 5, -1) * millimeter, "topCenter" : vector(45, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o275", { "bottomCenter" : vector(45, 15, -1) * millimeter, "topCenter" : vector(45, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o276", { "bottomCenter" : vector(45, 25, -1) * millimeter, "topCenter" : vector(45, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o277", { "bottomCenter" : vector(45, 35, -1) * millimeter, "topCenter" : vector(45, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o278", { "bottomCenter" : vector(45, 45, -1) * millimeter, "topCenter" : vector(45, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o279", { "bottomCenter" : vector(45, 55, -1) * millimeter, "topCenter" : vector(45, 55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o280", { "bottomCenter" : vector(45, 65, -1) * millimeter, "topCenter" : vector(45, 65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o281", { "bottomCenter" : vector(45, 75, -1) * millimeter, "topCenter" : vector(45, 75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o282", { "bottomCenter" : vector(55, -75, -1) * millimeter, "topCenter" : vector(55, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o283", { "bottomCenter" : vector(55, -65, -1) * millimeter, "topCenter" : vector(55, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o284", { "bottomCenter" : vector(55, -55, -1) * millimeter, "topCenter" : vector(55, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o285", { "bottomCenter" : vector(55, -45, -1) * millimeter, "topCenter" : vector(55, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o286", { "bottomCenter" : vector(55, -35, -1) * millimeter, "topCenter" : vector(55, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o287", { "bottomCenter" : vector(55, -25, -1) * millimeter, "topCenter" : vector(55, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o288", { "bottomCenter" : vector(55, -15, -1) * millimeter, "topCenter" : vector(55, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o289", { "bottomCenter" : vector(55, -5, -1) * millimeter, "topCenter" : vector(55, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o290", { "bottomCenter" : vector(55, 5, -1) * millimeter, "topCenter" : vector(55, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o291", { "bottomCenter" : vector(55, 15, -1) * millimeter, "topCenter" : vector(55, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o292", { "bottomCenter" : vector(55, 25, -1) * millimeter, "topCenter" : vector(55, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o293", { "bottomCenter" : vector(55, 35, -1) * millimeter, "topCenter" : vector(55, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o294", { "bottomCenter" : vector(55, 45, -1) * millimeter, "topCenter" : vector(55, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o295", { "bottomCenter" : vector(55, 55, -1) * millimeter, "topCenter" : vector(55, 55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o296", { "bottomCenter" : vector(55, 65, -1) * millimeter, "topCenter" : vector(55, 65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o297", { "bottomCenter" : vector(55, 75, -1) * millimeter, "topCenter" : vector(55, 75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o298", { "bottomCenter" : vector(65, -75, -1) * millimeter, "topCenter" : vector(65, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o299", { "bottomCenter" : vector(65, -65, -1) * millimeter, "topCenter" : vector(65, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o300", { "bottomCenter" : vector(65, -55, -1) * millimeter, "topCenter" : vector(65, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o301", { "bottomCenter" : vector(65, -45, -1) * millimeter, "topCenter" : vector(65, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o302", { "bottomCenter" : vector(65, -35, -1) * millimeter, "topCenter" : vector(65, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o303", { "bottomCenter" : vector(65, -25, -1) * millimeter, "topCenter" : vector(65, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o304", { "bottomCenter" : vector(65, -15, -1) * millimeter, "topCenter" : vector(65, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o305", { "bottomCenter" : vector(65, -5, -1) * millimeter, "topCenter" : vector(65, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o306", { "bottomCenter" : vector(65, 5, -1) * millimeter, "topCenter" : vector(65, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o307", { "bottomCenter" : vector(65, 15, -1) * millimeter, "topCenter" : vector(65, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o308", { "bottomCenter" : vector(65, 25, -1) * millimeter, "topCenter" : vector(65, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o309", { "bottomCenter" : vector(65, 35, -1) * millimeter, "topCenter" : vector(65, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o310", { "bottomCenter" : vector(65, 45, -1) * millimeter, "topCenter" : vector(65, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o311", { "bottomCenter" : vector(65, 55, -1) * millimeter, "topCenter" : vector(65, 55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o312", { "bottomCenter" : vector(65, 65, -1) * millimeter, "topCenter" : vector(65, 65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o313", { "bottomCenter" : vector(65, 75, -1) * millimeter, "topCenter" : vector(65, 75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o314", { "bottomCenter" : vector(75, -75, -1) * millimeter, "topCenter" : vector(75, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o315", { "bottomCenter" : vector(75, -65, -1) * millimeter, "topCenter" : vector(75, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o316", { "bottomCenter" : vector(75, -55, -1) * millimeter, "topCenter" : vector(75, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o317", { "bottomCenter" : vector(75, -45, -1) * millimeter, "topCenter" : vector(75, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o318", { "bottomCenter" : vector(75, -35, -1) * millimeter, "topCenter" : vector(75, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o319", { "bottomCenter" : vector(75, -25, -1) * millimeter, "topCenter" : vector(75, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o320", { "bottomCenter" : vector(75, -15, -1) * millimeter, "topCenter" : vector(75, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o321", { "bottomCenter" : vector(75, -5, -1) * millimeter, "topCenter" : vector(75, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o322", { "bottomCenter" : vector(75, 5, -1) * millimeter, "topCenter" : vector(75, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o323", { "bottomCenter" : vector(75, 15, -1) * millimeter, "topCenter" : vector(75, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o324", { "bottomCenter" : vector(75, 25, -1) * millimeter, "topCenter" : vector(75, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o325", { "bottomCenter" : vector(75, 35, -1) * millimeter, "topCenter" : vector(75, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o326", { "bottomCenter" : vector(75, 45, -1) * millimeter, "topCenter" : vector(75, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o327", { "bottomCenter" : vector(75, 55, -1) * millimeter, "topCenter" : vector(75, 55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o328", { "bottomCenter" : vector(75, 65, -1) * millimeter, "topCenter" : vector(75, 65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o329", { "bottomCenter" : vector(75, 75, -1) * millimeter, "topCenter" : vector(75, 75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o330", { "bottomCenter" : vector(85, -75, -1) * millimeter, "topCenter" : vector(85, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o331", { "bottomCenter" : vector(85, -65, -1) * millimeter, "topCenter" : vector(85, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o332", { "bottomCenter" : vector(85, -55, -1) * millimeter, "topCenter" : vector(85, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o333", { "bottomCenter" : vector(85, -45, -1) * millimeter, "topCenter" : vector(85, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o334", { "bottomCenter" : vector(85, -35, -1) * millimeter, "topCenter" : vector(85, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o335", { "bottomCenter" : vector(85, -25, -1) * millimeter, "topCenter" : vector(85, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o336", { "bottomCenter" : vector(85, -15, -1) * millimeter, "topCenter" : vector(85, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o337", { "bottomCenter" : vector(85, -5, -1) * millimeter, "topCenter" : vector(85, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o338", { "bottomCenter" : vector(85, 5, -1) * millimeter, "topCenter" : vector(85, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o339", { "bottomCenter" : vector(85, 15, -1) * millimeter, "topCenter" : vector(85, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o340", { "bottomCenter" : vector(85, 25, -1) * millimeter, "topCenter" : vector(85, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o341", { "bottomCenter" : vector(85, 35, -1) * millimeter, "topCenter" : vector(85, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o342", { "bottomCenter" : vector(85, 45, -1) * millimeter, "topCenter" : vector(85, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o343", { "bottomCenter" : vector(85, 55, -1) * millimeter, "topCenter" : vector(85, 55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o344", { "bottomCenter" : vector(85, 65, -1) * millimeter, "topCenter" : vector(85, 65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o345", { "bottomCenter" : vector(85, 75, -1) * millimeter, "topCenter" : vector(85, 75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o346", { "bottomCenter" : vector(95, -75, -1) * millimeter, "topCenter" : vector(95, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o347", { "bottomCenter" : vector(95, -65, -1) * millimeter, "topCenter" : vector(95, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o348", { "bottomCenter" : vector(95, -55, -1) * millimeter, "topCenter" : vector(95, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o349", { "bottomCenter" : vector(95, -45, -1) * millimeter, "topCenter" : vector(95, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o350", { "bottomCenter" : vector(95, -35, -1) * millimeter, "topCenter" : vector(95, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o351", { "bottomCenter" : vector(95, -25, -1) * millimeter, "topCenter" : vector(95, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o352", { "bottomCenter" : vector(95, -15, -1) * millimeter, "topCenter" : vector(95, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o353", { "bottomCenter" : vector(95, -5, -1) * millimeter, "topCenter" : vector(95, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o354", { "bottomCenter" : vector(95, 5, -1) * millimeter, "topCenter" : vector(95, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o355", { "bottomCenter" : vector(95, 15, -1) * millimeter, "topCenter" : vector(95, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o356", { "bottomCenter" : vector(95, 25, -1) * millimeter, "topCenter" : vector(95, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o357", { "bottomCenter" : vector(95, 35, -1) * millimeter, "topCenter" : vector(95, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o358", { "bottomCenter" : vector(95, 45, -1) * millimeter, "topCenter" : vector(95, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o359", { "bottomCenter" : vector(95, 55, -1) * millimeter, "topCenter" : vector(95, 55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o360", { "bottomCenter" : vector(95, 65, -1) * millimeter, "topCenter" : vector(95, 65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o361", { "bottomCenter" : vector(95, 75, -1) * millimeter, "topCenter" : vector(95, 75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o362", { "bottomCenter" : vector(105, -75, -1) * millimeter, "topCenter" : vector(105, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o363", { "bottomCenter" : vector(105, -65, -1) * millimeter, "topCenter" : vector(105, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o364", { "bottomCenter" : vector(105, -55, -1) * millimeter, "topCenter" : vector(105, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o365", { "bottomCenter" : vector(105, -45, -1) * millimeter, "topCenter" : vector(105, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o366", { "bottomCenter" : vector(105, -35, -1) * millimeter, "topCenter" : vector(105, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o367", { "bottomCenter" : vector(105, -25, -1) * millimeter, "topCenter" : vector(105, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o368", { "bottomCenter" : vector(105, -15, -1) * millimeter, "topCenter" : vector(105, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o369", { "bottomCenter" : vector(105, -5, -1) * millimeter, "topCenter" : vector(105, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o370", { "bottomCenter" : vector(105, 5, -1) * millimeter, "topCenter" : vector(105, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o371", { "bottomCenter" : vector(105, 15, -1) * millimeter, "topCenter" : vector(105, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o372", { "bottomCenter" : vector(105, 25, -1) * millimeter, "topCenter" : vector(105, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o373", { "bottomCenter" : vector(105, 35, -1) * millimeter, "topCenter" : vector(105, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o374", { "bottomCenter" : vector(105, 45, -1) * millimeter, "topCenter" : vector(105, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o375", { "bottomCenter" : vector(105, 55, -1) * millimeter, "topCenter" : vector(105, 55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o376", { "bottomCenter" : vector(105, 65, -1) * millimeter, "topCenter" : vector(105, 65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o377", { "bottomCenter" : vector(105, 75, -1) * millimeter, "topCenter" : vector(105, 75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o378", { "bottomCenter" : vector(115, -65, -1) * millimeter, "topCenter" : vector(115, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o379", { "bottomCenter" : vector(115, -55, -1) * millimeter, "topCenter" : vector(115, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o380", { "bottomCenter" : vector(115, -45, -1) * millimeter, "topCenter" : vector(115, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o381", { "bottomCenter" : vector(115, -35, -1) * millimeter, "topCenter" : vector(115, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o382", { "bottomCenter" : vector(115, -25, -1) * millimeter, "topCenter" : vector(115, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o383", { "bottomCenter" : vector(115, -15, -1) * millimeter, "topCenter" : vector(115, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o384", { "bottomCenter" : vector(115, -5, -1) * millimeter, "topCenter" : vector(115, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o385", { "bottomCenter" : vector(115, 5, -1) * millimeter, "topCenter" : vector(115, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o386", { "bottomCenter" : vector(115, 15, -1) * millimeter, "topCenter" : vector(115, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o387", { "bottomCenter" : vector(115, 25, -1) * millimeter, "topCenter" : vector(115, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o388", { "bottomCenter" : vector(115, 35, -1) * millimeter, "topCenter" : vector(115, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o389", { "bottomCenter" : vector(115, 45, -1) * millimeter, "topCenter" : vector(115, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o390", { "bottomCenter" : vector(115, 55, -1) * millimeter, "topCenter" : vector(115, 55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o391", { "bottomCenter" : vector(115, 65, -1) * millimeter, "topCenter" : vector(115, 65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    pgOp(context, C3 + "o392", vector(0, 85.9, 0) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-70, 112], [-70.058, 112.585], [-70.228, 113.148], [-70.506, 113.667], [-70.879, 114.121], [-71.333, 114.494], [-71.852, 114.772], [-72.415, 114.942], [-73, 115], [-97, 115], [-97.585, 114.942], [-98.148, 114.772], [-98.667, 114.494], [-99.121, 114.121], [-99.494, 113.667], [-99.772, 113.148], [-99.942, 112.585], [-100, 112], [-100, 88], [-99.942, 87.415], [-99.772, 86.852], [-99.494, 86.333], [-99.121, 85.879], [-98.667, 85.506], [-98.148, 85.228], [-97.585, 85.058], [-97, 85], [-73, 85], [-72.415, 85.058], [-71.852, 85.228], [-71.333, 85.506], [-70.879, 85.879], [-70.506, 86.333], [-70.228, 86.852], [-70.058, 87.415], [-70, 88]], 6.8);
    fCylinder(context, C3 + "o393", { "bottomCenter" : vector(-105, 83.5, 80) * millimeter, "topCenter" : vector(-105, 79.1, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o394", { "bottomCenter" : vector(-105, 83.5, 120) * millimeter, "topCenter" : vector(-105, 79.1, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o395", { "bottomCenter" : vector(-65, 83.5, 80) * millimeter, "topCenter" : vector(-65, 79.1, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o396", { "bottomCenter" : vector(-65, 83.5, 120) * millimeter, "topCenter" : vector(-65, 79.1, 120) * millimeter, "radius" : 1.7 * millimeter });
    pgOp(context, C3 + "o397", vector(0, 85.9, 0) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-15, 72], [-15.058, 72.585], [-15.228, 73.148], [-15.506, 73.667], [-15.879, 74.121], [-16.333, 74.494], [-16.852, 74.772], [-17.415, 74.942], [-18, 75], [-42, 75], [-42.585, 74.942], [-43.148, 74.772], [-43.667, 74.494], [-44.121, 74.121], [-44.494, 73.667], [-44.772, 73.148], [-44.942, 72.585], [-45, 72], [-45, 48], [-44.942, 47.415], [-44.772, 46.852], [-44.494, 46.333], [-44.121, 45.879], [-43.667, 45.506], [-43.148, 45.228], [-42.585, 45.058], [-42, 45], [-18, 45], [-17.415, 45.058], [-16.852, 45.228], [-16.333, 45.506], [-15.879, 45.879], [-15.506, 46.333], [-15.228, 46.852], [-15.058, 47.415], [-15, 48]], 6.8);
    fCylinder(context, C3 + "o398", { "bottomCenter" : vector(-50, 83.5, 40) * millimeter, "topCenter" : vector(-50, 79.1, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o399", { "bottomCenter" : vector(-50, 83.5, 80) * millimeter, "topCenter" : vector(-50, 79.1, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o400", { "bottomCenter" : vector(-10, 83.5, 40) * millimeter, "topCenter" : vector(-10, 79.1, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o401", { "bottomCenter" : vector(-10, 83.5, 80) * millimeter, "topCenter" : vector(-10, 79.1, 80) * millimeter, "radius" : 1.7 * millimeter });
    pgOp(context, C3 + "o402", vector(0, 85.9, 0) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[45, 72], [44.942, 72.585], [44.772, 73.148], [44.494, 73.667], [44.121, 74.121], [43.667, 74.494], [43.148, 74.772], [42.585, 74.942], [42, 75], [18, 75], [17.415, 74.942], [16.852, 74.772], [16.333, 74.494], [15.879, 74.121], [15.506, 73.667], [15.228, 73.148], [15.058, 72.585], [15, 72], [15, 48], [15.058, 47.415], [15.228, 46.852], [15.506, 46.333], [15.879, 45.879], [16.333, 45.506], [16.852, 45.228], [17.415, 45.058], [18, 45], [42, 45], [42.585, 45.058], [43.148, 45.228], [43.667, 45.506], [44.121, 45.879], [44.494, 46.333], [44.772, 46.852], [44.942, 47.415], [45, 48]], 6.8);
    fCylinder(context, C3 + "o403", { "bottomCenter" : vector(10, 83.5, 40) * millimeter, "topCenter" : vector(10, 79.1, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o404", { "bottomCenter" : vector(10, 83.5, 80) * millimeter, "topCenter" : vector(10, 79.1, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o405", { "bottomCenter" : vector(50, 83.5, 40) * millimeter, "topCenter" : vector(50, 79.1, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o406", { "bottomCenter" : vector(50, 83.5, 80) * millimeter, "topCenter" : vector(50, 79.1, 80) * millimeter, "radius" : 1.7 * millimeter });
    pgOp(context, C3 + "o407", vector(0, 85.9, 0) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[100, 112], [99.942, 112.585], [99.772, 113.148], [99.494, 113.667], [99.121, 114.121], [98.667, 114.494], [98.148, 114.772], [97.585, 114.942], [97, 115], [73, 115], [72.415, 114.942], [71.852, 114.772], [71.333, 114.494], [70.879, 114.121], [70.506, 113.667], [70.228, 113.148], [70.058, 112.585], [70, 112], [70, 88], [70.058, 87.415], [70.228, 86.852], [70.506, 86.333], [70.879, 85.879], [71.333, 85.506], [71.852, 85.228], [72.415, 85.058], [73, 85], [97, 85], [97.585, 85.058], [98.148, 85.228], [98.667, 85.506], [99.121, 85.879], [99.494, 86.333], [99.772, 86.852], [99.942, 87.415], [100, 88]], 6.8);
    fCylinder(context, C3 + "o408", { "bottomCenter" : vector(65, 83.5, 80) * millimeter, "topCenter" : vector(65, 79.1, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o409", { "bottomCenter" : vector(65, 83.5, 120) * millimeter, "topCenter" : vector(65, 79.1, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o410", { "bottomCenter" : vector(105, 83.5, 80) * millimeter, "topCenter" : vector(105, 79.1, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o411", { "bottomCenter" : vector(105, 83.5, 120) * millimeter, "topCenter" : vector(105, 79.1, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o412", { "bottomCenter" : vector(0, 83.5, 120) * millimeter, "topCenter" : vector(0, 79.1, 120) * millimeter, "radius" : 6 * millimeter });
    pgOp(context, C3 + "o413", vector(0, -76.7, 0) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[100, 132], [99.942, 132.585], [99.772, 133.148], [99.494, 133.667], [99.121, 134.121], [98.667, 134.494], [98.148, 134.772], [97.585, 134.942], [97, 135], [73, 135], [72.415, 134.942], [71.852, 134.772], [71.333, 134.494], [70.879, 134.121], [70.506, 133.667], [70.228, 133.148], [70.058, 132.585], [70, 132], [70, 108], [70.058, 107.415], [70.228, 106.852], [70.506, 106.333], [70.879, 105.879], [71.333, 105.506], [71.852, 105.228], [72.415, 105.058], [73, 105], [97, 105], [97.585, 105.058], [98.148, 105.228], [98.667, 105.506], [99.121, 105.879], [99.494, 106.333], [99.772, 106.852], [99.942, 107.415], [100, 108]], 6.8);
    fCylinder(context, C3 + "o414", { "bottomCenter" : vector(65, -83.5, 100) * millimeter, "topCenter" : vector(65, -79.1, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o415", { "bottomCenter" : vector(65, -83.5, 140) * millimeter, "topCenter" : vector(65, -79.1, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o416", { "bottomCenter" : vector(105, -83.5, 100) * millimeter, "topCenter" : vector(105, -79.1, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o417", { "bottomCenter" : vector(105, -83.5, 140) * millimeter, "topCenter" : vector(105, -79.1, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o418", { "bottomCenter" : vector(-115, -83.5, 20) * millimeter, "topCenter" : vector(-115, -79.1, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o419", { "bottomCenter" : vector(-115, -83.5, 40) * millimeter, "topCenter" : vector(-115, -79.1, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o420", { "bottomCenter" : vector(-115, -83.5, 60) * millimeter, "topCenter" : vector(-115, -79.1, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o421", { "bottomCenter" : vector(-115, -83.5, 80) * millimeter, "topCenter" : vector(-115, -79.1, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o422", { "bottomCenter" : vector(-115, -83.5, 100) * millimeter, "topCenter" : vector(-115, -79.1, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o423", { "bottomCenter" : vector(-115, -83.5, 120) * millimeter, "topCenter" : vector(-115, -79.1, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o424", { "bottomCenter" : vector(-115, -83.5, 140) * millimeter, "topCenter" : vector(-115, -79.1, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o425", { "bottomCenter" : vector(-95, -83.5, 20) * millimeter, "topCenter" : vector(-95, -79.1, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o426", { "bottomCenter" : vector(-95, -83.5, 40) * millimeter, "topCenter" : vector(-95, -79.1, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o427", { "bottomCenter" : vector(-95, -83.5, 60) * millimeter, "topCenter" : vector(-95, -79.1, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o428", { "bottomCenter" : vector(-95, -83.5, 80) * millimeter, "topCenter" : vector(-95, -79.1, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o429", { "bottomCenter" : vector(-95, -83.5, 100) * millimeter, "topCenter" : vector(-95, -79.1, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o430", { "bottomCenter" : vector(-95, -83.5, 120) * millimeter, "topCenter" : vector(-95, -79.1, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o431", { "bottomCenter" : vector(-95, -83.5, 140) * millimeter, "topCenter" : vector(-95, -79.1, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o432", { "bottomCenter" : vector(-75, -83.5, 20) * millimeter, "topCenter" : vector(-75, -79.1, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o433", { "bottomCenter" : vector(-75, -83.5, 40) * millimeter, "topCenter" : vector(-75, -79.1, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o434", { "bottomCenter" : vector(-75, -83.5, 60) * millimeter, "topCenter" : vector(-75, -79.1, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o435", { "bottomCenter" : vector(-75, -83.5, 80) * millimeter, "topCenter" : vector(-75, -79.1, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o436", { "bottomCenter" : vector(-75, -83.5, 100) * millimeter, "topCenter" : vector(-75, -79.1, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o437", { "bottomCenter" : vector(-75, -83.5, 120) * millimeter, "topCenter" : vector(-75, -79.1, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o438", { "bottomCenter" : vector(-75, -83.5, 140) * millimeter, "topCenter" : vector(-75, -79.1, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o439", { "bottomCenter" : vector(-55, -83.5, 20) * millimeter, "topCenter" : vector(-55, -79.1, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o440", { "bottomCenter" : vector(-55, -83.5, 40) * millimeter, "topCenter" : vector(-55, -79.1, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o441", { "bottomCenter" : vector(-55, -83.5, 60) * millimeter, "topCenter" : vector(-55, -79.1, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o442", { "bottomCenter" : vector(-55, -83.5, 80) * millimeter, "topCenter" : vector(-55, -79.1, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o443", { "bottomCenter" : vector(-55, -83.5, 100) * millimeter, "topCenter" : vector(-55, -79.1, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o444", { "bottomCenter" : vector(-55, -83.5, 120) * millimeter, "topCenter" : vector(-55, -79.1, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o445", { "bottomCenter" : vector(-55, -83.5, 140) * millimeter, "topCenter" : vector(-55, -79.1, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o446", { "bottomCenter" : vector(-35, -83.5, 20) * millimeter, "topCenter" : vector(-35, -79.1, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o447", { "bottomCenter" : vector(-35, -83.5, 40) * millimeter, "topCenter" : vector(-35, -79.1, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o448", { "bottomCenter" : vector(-35, -83.5, 60) * millimeter, "topCenter" : vector(-35, -79.1, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o449", { "bottomCenter" : vector(-35, -83.5, 80) * millimeter, "topCenter" : vector(-35, -79.1, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o450", { "bottomCenter" : vector(-35, -83.5, 100) * millimeter, "topCenter" : vector(-35, -79.1, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o451", { "bottomCenter" : vector(-35, -83.5, 120) * millimeter, "topCenter" : vector(-35, -79.1, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o452", { "bottomCenter" : vector(-35, -83.5, 140) * millimeter, "topCenter" : vector(-35, -79.1, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o453", { "bottomCenter" : vector(-15, -83.5, 20) * millimeter, "topCenter" : vector(-15, -79.1, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o454", { "bottomCenter" : vector(-15, -83.5, 40) * millimeter, "topCenter" : vector(-15, -79.1, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o455", { "bottomCenter" : vector(-15, -83.5, 60) * millimeter, "topCenter" : vector(-15, -79.1, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o456", { "bottomCenter" : vector(-15, -83.5, 80) * millimeter, "topCenter" : vector(-15, -79.1, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o457", { "bottomCenter" : vector(-15, -83.5, 100) * millimeter, "topCenter" : vector(-15, -79.1, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o458", { "bottomCenter" : vector(-15, -83.5, 120) * millimeter, "topCenter" : vector(-15, -79.1, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o459", { "bottomCenter" : vector(-15, -83.5, 140) * millimeter, "topCenter" : vector(-15, -79.1, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o460", { "bottomCenter" : vector(5, -83.5, 20) * millimeter, "topCenter" : vector(5, -79.1, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o461", { "bottomCenter" : vector(5, -83.5, 40) * millimeter, "topCenter" : vector(5, -79.1, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o462", { "bottomCenter" : vector(5, -83.5, 60) * millimeter, "topCenter" : vector(5, -79.1, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o463", { "bottomCenter" : vector(5, -83.5, 80) * millimeter, "topCenter" : vector(5, -79.1, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o464", { "bottomCenter" : vector(5, -83.5, 100) * millimeter, "topCenter" : vector(5, -79.1, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o465", { "bottomCenter" : vector(5, -83.5, 120) * millimeter, "topCenter" : vector(5, -79.1, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o466", { "bottomCenter" : vector(5, -83.5, 140) * millimeter, "topCenter" : vector(5, -79.1, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o467", { "bottomCenter" : vector(25, -83.5, 20) * millimeter, "topCenter" : vector(25, -79.1, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o468", { "bottomCenter" : vector(25, -83.5, 40) * millimeter, "topCenter" : vector(25, -79.1, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o469", { "bottomCenter" : vector(25, -83.5, 60) * millimeter, "topCenter" : vector(25, -79.1, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o470", { "bottomCenter" : vector(25, -83.5, 80) * millimeter, "topCenter" : vector(25, -79.1, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o471", { "bottomCenter" : vector(25, -83.5, 100) * millimeter, "topCenter" : vector(25, -79.1, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o472", { "bottomCenter" : vector(25, -83.5, 120) * millimeter, "topCenter" : vector(25, -79.1, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o473", { "bottomCenter" : vector(25, -83.5, 140) * millimeter, "topCenter" : vector(25, -79.1, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o474", { "bottomCenter" : vector(45, -83.5, 20) * millimeter, "topCenter" : vector(45, -79.1, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o475", { "bottomCenter" : vector(45, -83.5, 40) * millimeter, "topCenter" : vector(45, -79.1, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o476", { "bottomCenter" : vector(45, -83.5, 60) * millimeter, "topCenter" : vector(45, -79.1, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o477", { "bottomCenter" : vector(45, -83.5, 80) * millimeter, "topCenter" : vector(45, -79.1, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o478", { "bottomCenter" : vector(45, -83.5, 100) * millimeter, "topCenter" : vector(45, -79.1, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o479", { "bottomCenter" : vector(45, -83.5, 120) * millimeter, "topCenter" : vector(45, -79.1, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o480", { "bottomCenter" : vector(45, -83.5, 140) * millimeter, "topCenter" : vector(45, -79.1, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o481", { "bottomCenter" : vector(65, -83.5, 20) * millimeter, "topCenter" : vector(65, -79.1, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o482", { "bottomCenter" : vector(65, -83.5, 40) * millimeter, "topCenter" : vector(65, -79.1, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o483", { "bottomCenter" : vector(65, -83.5, 60) * millimeter, "topCenter" : vector(65, -79.1, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o484", { "bottomCenter" : vector(65, -83.5, 80) * millimeter, "topCenter" : vector(65, -79.1, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o485", { "bottomCenter" : vector(85, -83.5, 20) * millimeter, "topCenter" : vector(85, -79.1, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o486", { "bottomCenter" : vector(85, -83.5, 40) * millimeter, "topCenter" : vector(85, -79.1, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o487", { "bottomCenter" : vector(85, -83.5, 60) * millimeter, "topCenter" : vector(85, -79.1, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o488", { "bottomCenter" : vector(85, -83.5, 80) * millimeter, "topCenter" : vector(85, -79.1, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o489", { "bottomCenter" : vector(105, -83.5, 20) * millimeter, "topCenter" : vector(105, -79.1, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o490", { "bottomCenter" : vector(105, -83.5, 40) * millimeter, "topCenter" : vector(105, -79.1, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o491", { "bottomCenter" : vector(105, -83.5, 60) * millimeter, "topCenter" : vector(105, -79.1, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o492", { "bottomCenter" : vector(105, -83.5, 80) * millimeter, "topCenter" : vector(105, -79.1, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o493", { "bottomCenter" : vector(-115, 83.5, 20) * millimeter, "topCenter" : vector(-115, 79.1, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o494", { "bottomCenter" : vector(-115, 83.5, 40) * millimeter, "topCenter" : vector(-115, 79.1, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o495", { "bottomCenter" : vector(-115, 83.5, 60) * millimeter, "topCenter" : vector(-115, 79.1, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o496", { "bottomCenter" : vector(-115, 83.5, 80) * millimeter, "topCenter" : vector(-115, 79.1, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o497", { "bottomCenter" : vector(-115, 83.5, 100) * millimeter, "topCenter" : vector(-115, 79.1, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o498", { "bottomCenter" : vector(-115, 83.5, 120) * millimeter, "topCenter" : vector(-115, 79.1, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o499", { "bottomCenter" : vector(-115, 83.5, 140) * millimeter, "topCenter" : vector(-115, 79.1, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o500", { "bottomCenter" : vector(-95, 83.5, 20) * millimeter, "topCenter" : vector(-95, 79.1, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o501", { "bottomCenter" : vector(-95, 83.5, 40) * millimeter, "topCenter" : vector(-95, 79.1, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o502", { "bottomCenter" : vector(-95, 83.5, 60) * millimeter, "topCenter" : vector(-95, 79.1, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o503", { "bottomCenter" : vector(-95, 83.5, 140) * millimeter, "topCenter" : vector(-95, 79.1, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o504", { "bottomCenter" : vector(-75, 83.5, 20) * millimeter, "topCenter" : vector(-75, 79.1, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o505", { "bottomCenter" : vector(-75, 83.5, 40) * millimeter, "topCenter" : vector(-75, 79.1, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o506", { "bottomCenter" : vector(-75, 83.5, 60) * millimeter, "topCenter" : vector(-75, 79.1, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o507", { "bottomCenter" : vector(-75, 83.5, 140) * millimeter, "topCenter" : vector(-75, 79.1, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o508", { "bottomCenter" : vector(-55, 83.5, 20) * millimeter, "topCenter" : vector(-55, 79.1, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o509", { "bottomCenter" : vector(-55, 83.5, 100) * millimeter, "topCenter" : vector(-55, 79.1, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o510", { "bottomCenter" : vector(-55, 83.5, 120) * millimeter, "topCenter" : vector(-55, 79.1, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o511", { "bottomCenter" : vector(-55, 83.5, 140) * millimeter, "topCenter" : vector(-55, 79.1, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o512", { "bottomCenter" : vector(-35, 83.5, 20) * millimeter, "topCenter" : vector(-35, 79.1, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o513", { "bottomCenter" : vector(-35, 83.5, 100) * millimeter, "topCenter" : vector(-35, 79.1, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o514", { "bottomCenter" : vector(-35, 83.5, 120) * millimeter, "topCenter" : vector(-35, 79.1, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o515", { "bottomCenter" : vector(-35, 83.5, 140) * millimeter, "topCenter" : vector(-35, 79.1, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o516", { "bottomCenter" : vector(-15, 83.5, 20) * millimeter, "topCenter" : vector(-15, 79.1, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o517", { "bottomCenter" : vector(-15, 83.5, 100) * millimeter, "topCenter" : vector(-15, 79.1, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o518", { "bottomCenter" : vector(-15, 83.5, 120) * millimeter, "topCenter" : vector(-15, 79.1, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o519", { "bottomCenter" : vector(-15, 83.5, 140) * millimeter, "topCenter" : vector(-15, 79.1, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o520", { "bottomCenter" : vector(5, 83.5, 20) * millimeter, "topCenter" : vector(5, 79.1, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o521", { "bottomCenter" : vector(5, 83.5, 100) * millimeter, "topCenter" : vector(5, 79.1, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o522", { "bottomCenter" : vector(5, 83.5, 140) * millimeter, "topCenter" : vector(5, 79.1, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o523", { "bottomCenter" : vector(25, 83.5, 20) * millimeter, "topCenter" : vector(25, 79.1, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o524", { "bottomCenter" : vector(25, 83.5, 100) * millimeter, "topCenter" : vector(25, 79.1, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o525", { "bottomCenter" : vector(25, 83.5, 120) * millimeter, "topCenter" : vector(25, 79.1, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o526", { "bottomCenter" : vector(25, 83.5, 140) * millimeter, "topCenter" : vector(25, 79.1, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o527", { "bottomCenter" : vector(45, 83.5, 20) * millimeter, "topCenter" : vector(45, 79.1, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o528", { "bottomCenter" : vector(45, 83.5, 100) * millimeter, "topCenter" : vector(45, 79.1, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o529", { "bottomCenter" : vector(45, 83.5, 120) * millimeter, "topCenter" : vector(45, 79.1, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o530", { "bottomCenter" : vector(45, 83.5, 140) * millimeter, "topCenter" : vector(45, 79.1, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o531", { "bottomCenter" : vector(65, 83.5, 20) * millimeter, "topCenter" : vector(65, 79.1, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o532", { "bottomCenter" : vector(65, 83.5, 40) * millimeter, "topCenter" : vector(65, 79.1, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o533", { "bottomCenter" : vector(65, 83.5, 60) * millimeter, "topCenter" : vector(65, 79.1, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o534", { "bottomCenter" : vector(65, 83.5, 140) * millimeter, "topCenter" : vector(65, 79.1, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o535", { "bottomCenter" : vector(85, 83.5, 20) * millimeter, "topCenter" : vector(85, 79.1, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o536", { "bottomCenter" : vector(85, 83.5, 40) * millimeter, "topCenter" : vector(85, 79.1, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o537", { "bottomCenter" : vector(85, 83.5, 60) * millimeter, "topCenter" : vector(85, 79.1, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o538", { "bottomCenter" : vector(85, 83.5, 140) * millimeter, "topCenter" : vector(85, 79.1, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o539", { "bottomCenter" : vector(105, 83.5, 20) * millimeter, "topCenter" : vector(105, 79.1, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o540", { "bottomCenter" : vector(105, 83.5, 40) * millimeter, "topCenter" : vector(105, 79.1, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o541", { "bottomCenter" : vector(105, 83.5, 60) * millimeter, "topCenter" : vector(105, 79.1, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o542", { "bottomCenter" : vector(105, 83.5, 140) * millimeter, "topCenter" : vector(105, 79.1, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o543", { "bottomCenter" : vector(-124, -75, 20) * millimeter, "topCenter" : vector(-119.6, -75, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o544", { "bottomCenter" : vector(-124, -75, 40) * millimeter, "topCenter" : vector(-119.6, -75, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o545", { "bottomCenter" : vector(-124, -75, 60) * millimeter, "topCenter" : vector(-119.6, -75, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o546", { "bottomCenter" : vector(-124, -75, 80) * millimeter, "topCenter" : vector(-119.6, -75, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o547", { "bottomCenter" : vector(-124, -75, 100) * millimeter, "topCenter" : vector(-119.6, -75, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o548", { "bottomCenter" : vector(-124, -75, 120) * millimeter, "topCenter" : vector(-119.6, -75, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o549", { "bottomCenter" : vector(-124, -75, 140) * millimeter, "topCenter" : vector(-119.6, -75, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o550", { "bottomCenter" : vector(-124, -55, 20) * millimeter, "topCenter" : vector(-119.6, -55, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o551", { "bottomCenter" : vector(-124, -55, 40) * millimeter, "topCenter" : vector(-119.6, -55, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o552", { "bottomCenter" : vector(-124, -55, 60) * millimeter, "topCenter" : vector(-119.6, -55, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o553", { "bottomCenter" : vector(-124, -55, 80) * millimeter, "topCenter" : vector(-119.6, -55, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o554", { "bottomCenter" : vector(-124, -55, 100) * millimeter, "topCenter" : vector(-119.6, -55, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o555", { "bottomCenter" : vector(-124, -55, 120) * millimeter, "topCenter" : vector(-119.6, -55, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o556", { "bottomCenter" : vector(-124, -55, 140) * millimeter, "topCenter" : vector(-119.6, -55, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o557", { "bottomCenter" : vector(-124, -35, 20) * millimeter, "topCenter" : vector(-119.6, -35, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o558", { "bottomCenter" : vector(-124, -35, 40) * millimeter, "topCenter" : vector(-119.6, -35, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o559", { "bottomCenter" : vector(-124, -35, 60) * millimeter, "topCenter" : vector(-119.6, -35, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o560", { "bottomCenter" : vector(-124, -35, 80) * millimeter, "topCenter" : vector(-119.6, -35, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o561", { "bottomCenter" : vector(-124, -35, 100) * millimeter, "topCenter" : vector(-119.6, -35, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o562", { "bottomCenter" : vector(-124, -35, 120) * millimeter, "topCenter" : vector(-119.6, -35, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o563", { "bottomCenter" : vector(-124, -35, 140) * millimeter, "topCenter" : vector(-119.6, -35, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o564", { "bottomCenter" : vector(-124, -15, 20) * millimeter, "topCenter" : vector(-119.6, -15, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o565", { "bottomCenter" : vector(-124, -15, 40) * millimeter, "topCenter" : vector(-119.6, -15, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o566", { "bottomCenter" : vector(-124, -15, 60) * millimeter, "topCenter" : vector(-119.6, -15, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o567", { "bottomCenter" : vector(-124, -15, 80) * millimeter, "topCenter" : vector(-119.6, -15, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o568", { "bottomCenter" : vector(-124, -15, 100) * millimeter, "topCenter" : vector(-119.6, -15, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o569", { "bottomCenter" : vector(-124, -15, 120) * millimeter, "topCenter" : vector(-119.6, -15, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o570", { "bottomCenter" : vector(-124, -15, 140) * millimeter, "topCenter" : vector(-119.6, -15, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o571", { "bottomCenter" : vector(-124, 5, 20) * millimeter, "topCenter" : vector(-119.6, 5, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o572", { "bottomCenter" : vector(-124, 5, 40) * millimeter, "topCenter" : vector(-119.6, 5, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o573", { "bottomCenter" : vector(-124, 5, 60) * millimeter, "topCenter" : vector(-119.6, 5, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o574", { "bottomCenter" : vector(-124, 5, 80) * millimeter, "topCenter" : vector(-119.6, 5, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o575", { "bottomCenter" : vector(-124, 5, 100) * millimeter, "topCenter" : vector(-119.6, 5, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o576", { "bottomCenter" : vector(-124, 5, 120) * millimeter, "topCenter" : vector(-119.6, 5, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o577", { "bottomCenter" : vector(-124, 5, 140) * millimeter, "topCenter" : vector(-119.6, 5, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o578", { "bottomCenter" : vector(-124, 25, 20) * millimeter, "topCenter" : vector(-119.6, 25, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o579", { "bottomCenter" : vector(-124, 25, 40) * millimeter, "topCenter" : vector(-119.6, 25, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o580", { "bottomCenter" : vector(-124, 25, 60) * millimeter, "topCenter" : vector(-119.6, 25, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o581", { "bottomCenter" : vector(-124, 25, 80) * millimeter, "topCenter" : vector(-119.6, 25, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o582", { "bottomCenter" : vector(-124, 25, 100) * millimeter, "topCenter" : vector(-119.6, 25, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o583", { "bottomCenter" : vector(-124, 25, 120) * millimeter, "topCenter" : vector(-119.6, 25, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o584", { "bottomCenter" : vector(-124, 25, 140) * millimeter, "topCenter" : vector(-119.6, 25, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o585", { "bottomCenter" : vector(-124, 45, 20) * millimeter, "topCenter" : vector(-119.6, 45, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o586", { "bottomCenter" : vector(-124, 45, 40) * millimeter, "topCenter" : vector(-119.6, 45, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o587", { "bottomCenter" : vector(-124, 45, 60) * millimeter, "topCenter" : vector(-119.6, 45, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o588", { "bottomCenter" : vector(-124, 45, 80) * millimeter, "topCenter" : vector(-119.6, 45, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o589", { "bottomCenter" : vector(-124, 45, 100) * millimeter, "topCenter" : vector(-119.6, 45, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o590", { "bottomCenter" : vector(-124, 45, 120) * millimeter, "topCenter" : vector(-119.6, 45, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o591", { "bottomCenter" : vector(-124, 45, 140) * millimeter, "topCenter" : vector(-119.6, 45, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o592", { "bottomCenter" : vector(-124, 65, 20) * millimeter, "topCenter" : vector(-119.6, 65, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o593", { "bottomCenter" : vector(-124, 65, 40) * millimeter, "topCenter" : vector(-119.6, 65, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o594", { "bottomCenter" : vector(-124, 65, 60) * millimeter, "topCenter" : vector(-119.6, 65, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o595", { "bottomCenter" : vector(-124, 65, 80) * millimeter, "topCenter" : vector(-119.6, 65, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o596", { "bottomCenter" : vector(-124, 65, 100) * millimeter, "topCenter" : vector(-119.6, 65, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o597", { "bottomCenter" : vector(-124, 65, 120) * millimeter, "topCenter" : vector(-119.6, 65, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o598", { "bottomCenter" : vector(-124, 65, 140) * millimeter, "topCenter" : vector(-119.6, 65, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o599", { "bottomCenter" : vector(124, -75, 20) * millimeter, "topCenter" : vector(119.6, -75, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o600", { "bottomCenter" : vector(124, -75, 40) * millimeter, "topCenter" : vector(119.6, -75, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o601", { "bottomCenter" : vector(124, -75, 60) * millimeter, "topCenter" : vector(119.6, -75, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o602", { "bottomCenter" : vector(124, -75, 80) * millimeter, "topCenter" : vector(119.6, -75, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o603", { "bottomCenter" : vector(124, -75, 100) * millimeter, "topCenter" : vector(119.6, -75, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o604", { "bottomCenter" : vector(124, -75, 120) * millimeter, "topCenter" : vector(119.6, -75, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o605", { "bottomCenter" : vector(124, -75, 140) * millimeter, "topCenter" : vector(119.6, -75, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o606", { "bottomCenter" : vector(124, -55, 20) * millimeter, "topCenter" : vector(119.6, -55, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o607", { "bottomCenter" : vector(124, -55, 40) * millimeter, "topCenter" : vector(119.6, -55, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o608", { "bottomCenter" : vector(124, -55, 60) * millimeter, "topCenter" : vector(119.6, -55, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o609", { "bottomCenter" : vector(124, -55, 80) * millimeter, "topCenter" : vector(119.6, -55, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o610", { "bottomCenter" : vector(124, -55, 100) * millimeter, "topCenter" : vector(119.6, -55, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o611", { "bottomCenter" : vector(124, -55, 120) * millimeter, "topCenter" : vector(119.6, -55, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o612", { "bottomCenter" : vector(124, -55, 140) * millimeter, "topCenter" : vector(119.6, -55, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o613", { "bottomCenter" : vector(124, -35, 20) * millimeter, "topCenter" : vector(119.6, -35, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o614", { "bottomCenter" : vector(124, -35, 40) * millimeter, "topCenter" : vector(119.6, -35, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o615", { "bottomCenter" : vector(124, -35, 60) * millimeter, "topCenter" : vector(119.6, -35, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o616", { "bottomCenter" : vector(124, -35, 80) * millimeter, "topCenter" : vector(119.6, -35, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o617", { "bottomCenter" : vector(124, -35, 100) * millimeter, "topCenter" : vector(119.6, -35, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o618", { "bottomCenter" : vector(124, -35, 120) * millimeter, "topCenter" : vector(119.6, -35, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o619", { "bottomCenter" : vector(124, -35, 140) * millimeter, "topCenter" : vector(119.6, -35, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o620", { "bottomCenter" : vector(124, -15, 20) * millimeter, "topCenter" : vector(119.6, -15, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o621", { "bottomCenter" : vector(124, -15, 40) * millimeter, "topCenter" : vector(119.6, -15, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o622", { "bottomCenter" : vector(124, -15, 60) * millimeter, "topCenter" : vector(119.6, -15, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o623", { "bottomCenter" : vector(124, -15, 80) * millimeter, "topCenter" : vector(119.6, -15, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o624", { "bottomCenter" : vector(124, -15, 100) * millimeter, "topCenter" : vector(119.6, -15, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o625", { "bottomCenter" : vector(124, -15, 120) * millimeter, "topCenter" : vector(119.6, -15, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o626", { "bottomCenter" : vector(124, -15, 140) * millimeter, "topCenter" : vector(119.6, -15, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o627", { "bottomCenter" : vector(124, 5, 20) * millimeter, "topCenter" : vector(119.6, 5, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o628", { "bottomCenter" : vector(124, 5, 40) * millimeter, "topCenter" : vector(119.6, 5, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o629", { "bottomCenter" : vector(124, 5, 60) * millimeter, "topCenter" : vector(119.6, 5, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o630", { "bottomCenter" : vector(124, 5, 80) * millimeter, "topCenter" : vector(119.6, 5, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o631", { "bottomCenter" : vector(124, 5, 100) * millimeter, "topCenter" : vector(119.6, 5, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o632", { "bottomCenter" : vector(124, 5, 120) * millimeter, "topCenter" : vector(119.6, 5, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o633", { "bottomCenter" : vector(124, 5, 140) * millimeter, "topCenter" : vector(119.6, 5, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o634", { "bottomCenter" : vector(124, 25, 20) * millimeter, "topCenter" : vector(119.6, 25, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o635", { "bottomCenter" : vector(124, 25, 40) * millimeter, "topCenter" : vector(119.6, 25, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o636", { "bottomCenter" : vector(124, 25, 60) * millimeter, "topCenter" : vector(119.6, 25, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o637", { "bottomCenter" : vector(124, 25, 80) * millimeter, "topCenter" : vector(119.6, 25, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o638", { "bottomCenter" : vector(124, 25, 100) * millimeter, "topCenter" : vector(119.6, 25, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o639", { "bottomCenter" : vector(124, 25, 120) * millimeter, "topCenter" : vector(119.6, 25, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o640", { "bottomCenter" : vector(124, 25, 140) * millimeter, "topCenter" : vector(119.6, 25, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o641", { "bottomCenter" : vector(124, 45, 20) * millimeter, "topCenter" : vector(119.6, 45, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o642", { "bottomCenter" : vector(124, 45, 40) * millimeter, "topCenter" : vector(119.6, 45, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o643", { "bottomCenter" : vector(124, 45, 60) * millimeter, "topCenter" : vector(119.6, 45, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o644", { "bottomCenter" : vector(124, 45, 80) * millimeter, "topCenter" : vector(119.6, 45, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o645", { "bottomCenter" : vector(124, 45, 100) * millimeter, "topCenter" : vector(119.6, 45, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o646", { "bottomCenter" : vector(124, 45, 120) * millimeter, "topCenter" : vector(119.6, 45, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o647", { "bottomCenter" : vector(124, 45, 140) * millimeter, "topCenter" : vector(119.6, 45, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o648", { "bottomCenter" : vector(124, 65, 20) * millimeter, "topCenter" : vector(119.6, 65, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o649", { "bottomCenter" : vector(124, 65, 40) * millimeter, "topCenter" : vector(119.6, 65, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o650", { "bottomCenter" : vector(124, 65, 60) * millimeter, "topCenter" : vector(119.6, 65, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o651", { "bottomCenter" : vector(124, 65, 80) * millimeter, "topCenter" : vector(119.6, 65, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o652", { "bottomCenter" : vector(124, 65, 100) * millimeter, "topCenter" : vector(119.6, 65, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o653", { "bottomCenter" : vector(124, 65, 120) * millimeter, "topCenter" : vector(119.6, 65, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o654", { "bottomCenter" : vector(124, 65, 140) * millimeter, "topCenter" : vector(119.6, 65, 140) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 3";
    cutAll(context, id + "pkWanne_x3", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), qCreatedBy(C3, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), "Wanne V1 (gedruckt)", color(0.87, 0.81, 0.69));
}

function pk_pkAufsatz(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkAufsatz_a0";
    pgOp(context, A0 + "s0", vector(0, 0, 155) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[123, 74.5], [122.846, 76.061], [122.391, 77.561], [121.652, 78.945], [120.657, 80.157], [119.445, 81.152], [118.061, 81.891], [116.561, 82.346], [115, 82.5], [-115, 82.5], [-116.561, 82.346], [-118.061, 81.891], [-119.445, 81.152], [-120.657, 80.157], [-121.652, 78.945], [-122.391, 77.561], [-122.846, 76.061], [-123, 74.5], [-123, -74.5], [-122.846, -76.061], [-122.391, -77.561], [-121.652, -78.945], [-120.657, -80.157], [-119.445, -81.152], [-118.061, -81.891], [-116.561, -82.346], [-115, -82.5], [115, -82.5], [116.561, -82.346], [118.061, -81.891], [119.445, -81.152], [120.657, -80.157], [121.652, -78.945], [122.391, -77.561], [122.846, -76.061], [123, -74.5]], 67);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkAufsatz_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkAufsatz_c1";
    pgOp(context, C1 + "o0", vector(0, 0, 158) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[120.6, 74.5], [120.492, 75.593], [120.174, 76.643], [119.656, 77.611], [118.96, 78.46], [118.111, 79.156], [117.143, 79.674], [116.093, 79.992], [115, 80.1], [-115, 80.1], [-116.093, 79.992], [-117.143, 79.674], [-118.111, 79.156], [-118.96, 78.46], [-119.656, 77.611], [-120.174, 76.643], [-120.492, 75.593], [-120.6, 74.5], [-120.6, -74.5], [-120.492, -75.593], [-120.174, -76.643], [-119.656, -77.611], [-118.96, -78.46], [-118.111, -79.156], [-117.143, -79.674], [-116.093, -79.992], [-115, -80.1], [115, -80.1], [116.093, -79.992], [117.143, -79.674], [118.111, -79.156], [118.96, -78.46], [119.656, -77.611], [120.174, -76.643], [120.492, -75.593], [120.6, -74.5]], 65);
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkAufsatz_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "pkAufsatz_a2";
    pgOp(context, A2 + "s0", vector(0, 0, 151) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[114.2, 72.7], [114.181, 72.895], [114.124, 73.083], [114.031, 73.256], [113.907, 73.407], [113.756, 73.531], [113.583, 73.624], [113.395, 73.681], [113.2, 73.7], [-113.2, 73.7], [-113.395, 73.681], [-113.583, 73.624], [-113.756, 73.531], [-113.907, 73.407], [-114.031, 73.256], [-114.124, 73.083], [-114.181, 72.895], [-114.2, 72.7], [-114.2, -72.7], [-114.181, -72.895], [-114.124, -73.083], [-114.031, -73.256], [-113.907, -73.407], [-113.756, -73.531], [-113.583, -73.624], [-113.395, -73.681], [-113.2, -73.7], [113.2, -73.7], [113.395, -73.681], [113.583, -73.624], [113.756, -73.531], [113.907, -73.407], [114.031, -73.256], [114.124, -73.083], [114.181, -72.895], [114.2, -72.7]], 4.01);
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "pkAufsatz_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 3";
    const C3 = id + "pkAufsatz_c3";
    pgOp(context, C3 + "o0", vector(0, 0, 150) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[112.2, 70.7], [112.181, 70.895], [112.124, 71.083], [112.031, 71.256], [111.907, 71.407], [111.756, 71.531], [111.583, 71.624], [111.395, 71.681], [111.2, 71.7], [-111.2, 71.7], [-111.395, 71.681], [-111.583, 71.624], [-111.756, 71.531], [-111.907, 71.407], [-112.031, 71.256], [-112.124, 71.083], [-112.181, 70.895], [-112.2, 70.7], [-112.2, -70.7], [-112.181, -70.895], [-112.124, -71.083], [-112.031, -71.256], [-111.907, -71.407], [-111.756, -71.531], [-111.583, -71.624], [-111.395, -71.681], [-111.2, -71.7], [111.2, -71.7], [111.395, -71.681], [111.583, -71.624], [111.756, -71.531], [111.907, -71.407], [112.031, -71.256], [112.124, -71.083], [112.181, -70.895], [112.2, -70.7]], 5);
    fCylinder(context, C3 + "o1", { "bottomCenter" : vector(-116.6, -76.1, 150) * millimeter, "topCenter" : vector(-116.6, -76.1, 155) * millimeter, "radius" : 7.1 * millimeter });
    fCylinder(context, C3 + "o2", { "bottomCenter" : vector(-116.6, 76.1, 150) * millimeter, "topCenter" : vector(-116.6, 76.1, 155) * millimeter, "radius" : 7.1 * millimeter });
    fCylinder(context, C3 + "o3", { "bottomCenter" : vector(116.6, -76.1, 150) * millimeter, "topCenter" : vector(116.6, -76.1, 155) * millimeter, "radius" : 7.1 * millimeter });
    fCylinder(context, C3 + "o4", { "bottomCenter" : vector(116.6, 76.1, 150) * millimeter, "topCenter" : vector(116.6, 76.1, 155) * millimeter, "radius" : 7.1 * millimeter });
    prog[] = "Abziehen Stufe 3";
    cutAll(context, id + "pkAufsatz_x3", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), qCreatedBy(C3, EntityType.BODY));
    prog[] = "Körper Stufe 4";
    const A4 = id + "pkAufsatz_a4";
    fCylinder(context, A4 + "s0", { "bottomCenter" : vector(-116.6, -76.1, 156) * millimeter, "topCenter" : vector(-116.6, -76.1, 222) * millimeter, "radius" : 6.5 * millimeter });
    fCylinder(context, A4 + "s1", { "bottomCenter" : vector(-116.6, 76.1, 156) * millimeter, "topCenter" : vector(-116.6, 76.1, 222) * millimeter, "radius" : 6.5 * millimeter });
    fCylinder(context, A4 + "s2", { "bottomCenter" : vector(116.6, -76.1, 156) * millimeter, "topCenter" : vector(116.6, -76.1, 222) * millimeter, "radius" : 6.5 * millimeter });
    fCylinder(context, A4 + "s3", { "bottomCenter" : vector(116.6, 76.1, 156) * millimeter, "topCenter" : vector(116.6, 76.1, 222) * millimeter, "radius" : 6.5 * millimeter });
    fCylinder(context, A4 + "s4", { "bottomCenter" : vector(-106, -71, 206) * millimeter, "topCenter" : vector(-106, -71, 222) * millimeter, "radius" : 4.5 * millimeter });
    fCylinder(context, A4 + "s5", { "bottomCenter" : vector(-106, 71, 206) * millimeter, "topCenter" : vector(-106, 71, 222) * millimeter, "radius" : 4.5 * millimeter });
    fCylinder(context, A4 + "s6", { "bottomCenter" : vector(106, -71, 206) * millimeter, "topCenter" : vector(106, -71, 222) * millimeter, "radius" : 4.5 * millimeter });
    fCylinder(context, A4 + "s7", { "bottomCenter" : vector(106, 71, 206) * millimeter, "topCenter" : vector(106, 71, 222) * millimeter, "radius" : 4.5 * millimeter });
    coneOp(context, A4 + "s8", vector(-106, -71, 206.01) * millimeter, vector(-106, -71, 201.8) * millimeter, 4.5, 0.3);
    coneOp(context, A4 + "s9", vector(-106, 71, 206.01) * millimeter, vector(-106, 71, 201.8) * millimeter, 4.5, 0.3);
    coneOp(context, A4 + "s10", vector(106, -71, 206.01) * millimeter, vector(106, -71, 201.8) * millimeter, 4.5, 0.3);
    coneOp(context, A4 + "s11", vector(106, 71, 206.01) * millimeter, vector(106, 71, 201.8) * millimeter, 4.5, 0.3);
    prog[] = "Vereinigen Stufe 4";
    unionAll(context, id + "pkAufsatz_u4", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 5";
    const C5 = id + "pkAufsatz_c5";
    fCuboid(context, C5 + "o0", { "corner1" : vector(123, -87.5, 150) * millimeter, "corner2" : vector(128, 87.5, 223) * millimeter });
    fCuboid(context, C5 + "o1", { "corner1" : vector(-128, -87.5, 150) * millimeter, "corner2" : vector(-123, 87.5, 223) * millimeter });
    fCuboid(context, C5 + "o2", { "corner1" : vector(-128, 82.5, 150) * millimeter, "corner2" : vector(128, 87.5, 223) * millimeter });
    fCuboid(context, C5 + "o3", { "corner1" : vector(-128, -87.5, 150) * millimeter, "corner2" : vector(128, -82.5, 223) * millimeter });
    pgOp(context, C5 + "o4", vector(0, 0, 150) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[-123, -82.5], [-123, -74.5], [-122.846, -76.061], [-122.391, -77.561], [-121.652, -78.945], [-120.657, -80.157], [-119.445, -81.152], [-118.061, -81.891], [-116.561, -82.346], [-115, -82.5]], 73);
    pgOp(context, C5 + "o5", vector(0, 0, 150) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[-123, 82.5], [-123, 74.5], [-122.846, 76.061], [-122.391, 77.561], [-121.652, 78.945], [-120.657, 80.157], [-119.445, 81.152], [-118.061, 81.891], [-116.561, 82.346], [-115, 82.5]], 73);
    pgOp(context, C5 + "o6", vector(0, 0, 150) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[123, -82.5], [123, -74.5], [122.846, -76.061], [122.391, -77.561], [121.652, -78.945], [120.657, -80.157], [119.445, -81.152], [118.061, -81.891], [116.561, -82.346], [115, -82.5]], 73);
    pgOp(context, C5 + "o7", vector(0, 0, 150) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[123, 82.5], [123, 74.5], [122.846, 76.061], [122.391, 77.561], [121.652, 78.945], [120.657, 80.157], [119.445, 81.152], [118.061, 81.891], [116.561, 82.346], [115, 82.5]], 73);
    fCylinder(context, C5 + "o8", { "bottomCenter" : vector(-116.6, -76.1, 150) * millimeter, "topCenter" : vector(-116.6, -76.1, 167) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o9", { "bottomCenter" : vector(-116.6, 76.1, 150) * millimeter, "topCenter" : vector(-116.6, 76.1, 167) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o10", { "bottomCenter" : vector(116.6, -76.1, 150) * millimeter, "topCenter" : vector(116.6, -76.1, 167) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o11", { "bottomCenter" : vector(116.6, 76.1, 150) * millimeter, "topCenter" : vector(116.6, 76.1, 167) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o12", { "bottomCenter" : vector(-116.6, -76.1, 167) * millimeter, "topCenter" : vector(-116.6, -76.1, 223) * millimeter, "radius" : 3.4 * millimeter });
    fCylinder(context, C5 + "o13", { "bottomCenter" : vector(-116.6, 76.1, 167) * millimeter, "topCenter" : vector(-116.6, 76.1, 223) * millimeter, "radius" : 3.4 * millimeter });
    fCylinder(context, C5 + "o14", { "bottomCenter" : vector(116.6, -76.1, 167) * millimeter, "topCenter" : vector(116.6, -76.1, 223) * millimeter, "radius" : 3.4 * millimeter });
    fCylinder(context, C5 + "o15", { "bottomCenter" : vector(116.6, 76.1, 167) * millimeter, "topCenter" : vector(116.6, 76.1, 223) * millimeter, "radius" : 3.4 * millimeter });
    fCylinder(context, C5 + "o16", { "bottomCenter" : vector(-106, -71, 205) * millimeter, "topCenter" : vector(-106, -71, 223) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C5 + "o17", { "bottomCenter" : vector(-106, 71, 205) * millimeter, "topCenter" : vector(-106, 71, 223) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C5 + "o18", { "bottomCenter" : vector(106, -71, 205) * millimeter, "topCenter" : vector(106, -71, 223) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C5 + "o19", { "bottomCenter" : vector(106, 71, 205) * millimeter, "topCenter" : vector(106, 71, 223) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C5 + "o20", { "bottomCenter" : vector(-105, -65, 154) * millimeter, "topCenter" : vector(-105, -65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o21", { "bottomCenter" : vector(-105, -55, 154) * millimeter, "topCenter" : vector(-105, -55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o22", { "bottomCenter" : vector(-105, -45, 154) * millimeter, "topCenter" : vector(-105, -45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o23", { "bottomCenter" : vector(-105, -35, 154) * millimeter, "topCenter" : vector(-105, -35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o24", { "bottomCenter" : vector(-105, -25, 154) * millimeter, "topCenter" : vector(-105, -25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o25", { "bottomCenter" : vector(-105, -15, 154) * millimeter, "topCenter" : vector(-105, -15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o26", { "bottomCenter" : vector(-105, -5, 154) * millimeter, "topCenter" : vector(-105, -5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o27", { "bottomCenter" : vector(-105, 5, 154) * millimeter, "topCenter" : vector(-105, 5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o28", { "bottomCenter" : vector(-105, 15, 154) * millimeter, "topCenter" : vector(-105, 15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o29", { "bottomCenter" : vector(-105, 25, 154) * millimeter, "topCenter" : vector(-105, 25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o30", { "bottomCenter" : vector(-105, 35, 154) * millimeter, "topCenter" : vector(-105, 35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o31", { "bottomCenter" : vector(-105, 45, 154) * millimeter, "topCenter" : vector(-105, 45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o32", { "bottomCenter" : vector(-105, 55, 154) * millimeter, "topCenter" : vector(-105, 55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o33", { "bottomCenter" : vector(-105, 65, 154) * millimeter, "topCenter" : vector(-105, 65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o34", { "bottomCenter" : vector(-95, -65, 154) * millimeter, "topCenter" : vector(-95, -65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o35", { "bottomCenter" : vector(-95, -55, 154) * millimeter, "topCenter" : vector(-95, -55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o36", { "bottomCenter" : vector(-95, -45, 154) * millimeter, "topCenter" : vector(-95, -45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o37", { "bottomCenter" : vector(-95, -35, 154) * millimeter, "topCenter" : vector(-95, -35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o38", { "bottomCenter" : vector(-95, -25, 154) * millimeter, "topCenter" : vector(-95, -25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o39", { "bottomCenter" : vector(-95, -15, 154) * millimeter, "topCenter" : vector(-95, -15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o40", { "bottomCenter" : vector(-95, -5, 154) * millimeter, "topCenter" : vector(-95, -5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o41", { "bottomCenter" : vector(-95, 5, 154) * millimeter, "topCenter" : vector(-95, 5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o42", { "bottomCenter" : vector(-95, 15, 154) * millimeter, "topCenter" : vector(-95, 15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o43", { "bottomCenter" : vector(-95, 25, 154) * millimeter, "topCenter" : vector(-95, 25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o44", { "bottomCenter" : vector(-95, 35, 154) * millimeter, "topCenter" : vector(-95, 35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o45", { "bottomCenter" : vector(-95, 45, 154) * millimeter, "topCenter" : vector(-95, 45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o46", { "bottomCenter" : vector(-95, 55, 154) * millimeter, "topCenter" : vector(-95, 55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o47", { "bottomCenter" : vector(-95, 65, 154) * millimeter, "topCenter" : vector(-95, 65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o48", { "bottomCenter" : vector(-85, -65, 154) * millimeter, "topCenter" : vector(-85, -65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o49", { "bottomCenter" : vector(-85, -55, 154) * millimeter, "topCenter" : vector(-85, -55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o50", { "bottomCenter" : vector(-85, -45, 154) * millimeter, "topCenter" : vector(-85, -45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o51", { "bottomCenter" : vector(-85, -35, 154) * millimeter, "topCenter" : vector(-85, -35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o52", { "bottomCenter" : vector(-85, -25, 154) * millimeter, "topCenter" : vector(-85, -25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o53", { "bottomCenter" : vector(-85, -15, 154) * millimeter, "topCenter" : vector(-85, -15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o54", { "bottomCenter" : vector(-85, -5, 154) * millimeter, "topCenter" : vector(-85, -5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o55", { "bottomCenter" : vector(-85, 5, 154) * millimeter, "topCenter" : vector(-85, 5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o56", { "bottomCenter" : vector(-85, 15, 154) * millimeter, "topCenter" : vector(-85, 15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o57", { "bottomCenter" : vector(-85, 25, 154) * millimeter, "topCenter" : vector(-85, 25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o58", { "bottomCenter" : vector(-85, 35, 154) * millimeter, "topCenter" : vector(-85, 35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o59", { "bottomCenter" : vector(-85, 45, 154) * millimeter, "topCenter" : vector(-85, 45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o60", { "bottomCenter" : vector(-85, 55, 154) * millimeter, "topCenter" : vector(-85, 55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o61", { "bottomCenter" : vector(-85, 65, 154) * millimeter, "topCenter" : vector(-85, 65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o62", { "bottomCenter" : vector(-75, -65, 154) * millimeter, "topCenter" : vector(-75, -65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o63", { "bottomCenter" : vector(-75, -55, 154) * millimeter, "topCenter" : vector(-75, -55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o64", { "bottomCenter" : vector(-75, -45, 154) * millimeter, "topCenter" : vector(-75, -45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o65", { "bottomCenter" : vector(-75, -35, 154) * millimeter, "topCenter" : vector(-75, -35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o66", { "bottomCenter" : vector(-75, -25, 154) * millimeter, "topCenter" : vector(-75, -25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o67", { "bottomCenter" : vector(-75, -15, 154) * millimeter, "topCenter" : vector(-75, -15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o68", { "bottomCenter" : vector(-75, -5, 154) * millimeter, "topCenter" : vector(-75, -5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o69", { "bottomCenter" : vector(-75, 5, 154) * millimeter, "topCenter" : vector(-75, 5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o70", { "bottomCenter" : vector(-75, 15, 154) * millimeter, "topCenter" : vector(-75, 15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o71", { "bottomCenter" : vector(-75, 25, 154) * millimeter, "topCenter" : vector(-75, 25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o72", { "bottomCenter" : vector(-75, 35, 154) * millimeter, "topCenter" : vector(-75, 35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o73", { "bottomCenter" : vector(-75, 45, 154) * millimeter, "topCenter" : vector(-75, 45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o74", { "bottomCenter" : vector(-75, 55, 154) * millimeter, "topCenter" : vector(-75, 55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o75", { "bottomCenter" : vector(-75, 65, 154) * millimeter, "topCenter" : vector(-75, 65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o76", { "bottomCenter" : vector(-65, -65, 154) * millimeter, "topCenter" : vector(-65, -65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o77", { "bottomCenter" : vector(-65, -55, 154) * millimeter, "topCenter" : vector(-65, -55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o78", { "bottomCenter" : vector(-65, -45, 154) * millimeter, "topCenter" : vector(-65, -45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o79", { "bottomCenter" : vector(-65, -35, 154) * millimeter, "topCenter" : vector(-65, -35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o80", { "bottomCenter" : vector(-65, -25, 154) * millimeter, "topCenter" : vector(-65, -25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o81", { "bottomCenter" : vector(-65, -15, 154) * millimeter, "topCenter" : vector(-65, -15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o82", { "bottomCenter" : vector(-65, -5, 154) * millimeter, "topCenter" : vector(-65, -5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o83", { "bottomCenter" : vector(-65, 5, 154) * millimeter, "topCenter" : vector(-65, 5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o84", { "bottomCenter" : vector(-65, 15, 154) * millimeter, "topCenter" : vector(-65, 15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o85", { "bottomCenter" : vector(-65, 25, 154) * millimeter, "topCenter" : vector(-65, 25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o86", { "bottomCenter" : vector(-65, 35, 154) * millimeter, "topCenter" : vector(-65, 35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o87", { "bottomCenter" : vector(-65, 45, 154) * millimeter, "topCenter" : vector(-65, 45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o88", { "bottomCenter" : vector(-65, 55, 154) * millimeter, "topCenter" : vector(-65, 55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o89", { "bottomCenter" : vector(-65, 65, 154) * millimeter, "topCenter" : vector(-65, 65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o90", { "bottomCenter" : vector(-55, -65, 154) * millimeter, "topCenter" : vector(-55, -65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o91", { "bottomCenter" : vector(-55, -55, 154) * millimeter, "topCenter" : vector(-55, -55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o92", { "bottomCenter" : vector(-55, -45, 154) * millimeter, "topCenter" : vector(-55, -45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o93", { "bottomCenter" : vector(-55, -35, 154) * millimeter, "topCenter" : vector(-55, -35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o94", { "bottomCenter" : vector(-55, -25, 154) * millimeter, "topCenter" : vector(-55, -25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o95", { "bottomCenter" : vector(-55, -15, 154) * millimeter, "topCenter" : vector(-55, -15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o96", { "bottomCenter" : vector(-55, -5, 154) * millimeter, "topCenter" : vector(-55, -5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o97", { "bottomCenter" : vector(-55, 5, 154) * millimeter, "topCenter" : vector(-55, 5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o98", { "bottomCenter" : vector(-55, 15, 154) * millimeter, "topCenter" : vector(-55, 15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o99", { "bottomCenter" : vector(-55, 25, 154) * millimeter, "topCenter" : vector(-55, 25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o100", { "bottomCenter" : vector(-55, 35, 154) * millimeter, "topCenter" : vector(-55, 35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o101", { "bottomCenter" : vector(-55, 45, 154) * millimeter, "topCenter" : vector(-55, 45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o102", { "bottomCenter" : vector(-55, 55, 154) * millimeter, "topCenter" : vector(-55, 55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o103", { "bottomCenter" : vector(-55, 65, 154) * millimeter, "topCenter" : vector(-55, 65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o104", { "bottomCenter" : vector(-45, -65, 154) * millimeter, "topCenter" : vector(-45, -65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o105", { "bottomCenter" : vector(-45, -55, 154) * millimeter, "topCenter" : vector(-45, -55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o106", { "bottomCenter" : vector(-45, -45, 154) * millimeter, "topCenter" : vector(-45, -45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o107", { "bottomCenter" : vector(-45, -35, 154) * millimeter, "topCenter" : vector(-45, -35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o108", { "bottomCenter" : vector(-45, -25, 154) * millimeter, "topCenter" : vector(-45, -25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o109", { "bottomCenter" : vector(-45, -15, 154) * millimeter, "topCenter" : vector(-45, -15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o110", { "bottomCenter" : vector(-45, -5, 154) * millimeter, "topCenter" : vector(-45, -5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o111", { "bottomCenter" : vector(-45, 5, 154) * millimeter, "topCenter" : vector(-45, 5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o112", { "bottomCenter" : vector(-45, 15, 154) * millimeter, "topCenter" : vector(-45, 15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o113", { "bottomCenter" : vector(-45, 25, 154) * millimeter, "topCenter" : vector(-45, 25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o114", { "bottomCenter" : vector(-45, 35, 154) * millimeter, "topCenter" : vector(-45, 35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o115", { "bottomCenter" : vector(-45, 45, 154) * millimeter, "topCenter" : vector(-45, 45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o116", { "bottomCenter" : vector(-45, 55, 154) * millimeter, "topCenter" : vector(-45, 55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o117", { "bottomCenter" : vector(-45, 65, 154) * millimeter, "topCenter" : vector(-45, 65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o118", { "bottomCenter" : vector(-35, -65, 154) * millimeter, "topCenter" : vector(-35, -65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o119", { "bottomCenter" : vector(-35, -55, 154) * millimeter, "topCenter" : vector(-35, -55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o120", { "bottomCenter" : vector(-35, -45, 154) * millimeter, "topCenter" : vector(-35, -45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o121", { "bottomCenter" : vector(-35, -35, 154) * millimeter, "topCenter" : vector(-35, -35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o122", { "bottomCenter" : vector(-35, -25, 154) * millimeter, "topCenter" : vector(-35, -25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o123", { "bottomCenter" : vector(-35, -15, 154) * millimeter, "topCenter" : vector(-35, -15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o124", { "bottomCenter" : vector(-35, -5, 154) * millimeter, "topCenter" : vector(-35, -5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o125", { "bottomCenter" : vector(-35, 5, 154) * millimeter, "topCenter" : vector(-35, 5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o126", { "bottomCenter" : vector(-35, 15, 154) * millimeter, "topCenter" : vector(-35, 15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o127", { "bottomCenter" : vector(-35, 25, 154) * millimeter, "topCenter" : vector(-35, 25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o128", { "bottomCenter" : vector(-35, 35, 154) * millimeter, "topCenter" : vector(-35, 35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o129", { "bottomCenter" : vector(-35, 45, 154) * millimeter, "topCenter" : vector(-35, 45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o130", { "bottomCenter" : vector(-35, 55, 154) * millimeter, "topCenter" : vector(-35, 55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o131", { "bottomCenter" : vector(-35, 65, 154) * millimeter, "topCenter" : vector(-35, 65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o132", { "bottomCenter" : vector(-25, -65, 154) * millimeter, "topCenter" : vector(-25, -65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o133", { "bottomCenter" : vector(-25, -55, 154) * millimeter, "topCenter" : vector(-25, -55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o134", { "bottomCenter" : vector(-25, -45, 154) * millimeter, "topCenter" : vector(-25, -45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o135", { "bottomCenter" : vector(-25, -35, 154) * millimeter, "topCenter" : vector(-25, -35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o136", { "bottomCenter" : vector(-25, -25, 154) * millimeter, "topCenter" : vector(-25, -25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o137", { "bottomCenter" : vector(-25, -15, 154) * millimeter, "topCenter" : vector(-25, -15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o138", { "bottomCenter" : vector(-25, -5, 154) * millimeter, "topCenter" : vector(-25, -5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o139", { "bottomCenter" : vector(-25, 5, 154) * millimeter, "topCenter" : vector(-25, 5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o140", { "bottomCenter" : vector(-25, 15, 154) * millimeter, "topCenter" : vector(-25, 15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o141", { "bottomCenter" : vector(-25, 25, 154) * millimeter, "topCenter" : vector(-25, 25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o142", { "bottomCenter" : vector(-25, 35, 154) * millimeter, "topCenter" : vector(-25, 35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o143", { "bottomCenter" : vector(-15, -65, 154) * millimeter, "topCenter" : vector(-15, -65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o144", { "bottomCenter" : vector(-15, -55, 154) * millimeter, "topCenter" : vector(-15, -55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o145", { "bottomCenter" : vector(-15, -45, 154) * millimeter, "topCenter" : vector(-15, -45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o146", { "bottomCenter" : vector(-15, -35, 154) * millimeter, "topCenter" : vector(-15, -35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o147", { "bottomCenter" : vector(-15, -25, 154) * millimeter, "topCenter" : vector(-15, -25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o148", { "bottomCenter" : vector(-15, -15, 154) * millimeter, "topCenter" : vector(-15, -15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o149", { "bottomCenter" : vector(-15, -5, 154) * millimeter, "topCenter" : vector(-15, -5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o150", { "bottomCenter" : vector(-15, 5, 154) * millimeter, "topCenter" : vector(-15, 5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o151", { "bottomCenter" : vector(-15, 15, 154) * millimeter, "topCenter" : vector(-15, 15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o152", { "bottomCenter" : vector(-15, 25, 154) * millimeter, "topCenter" : vector(-15, 25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o153", { "bottomCenter" : vector(-15, 35, 154) * millimeter, "topCenter" : vector(-15, 35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o154", { "bottomCenter" : vector(-5, -65, 154) * millimeter, "topCenter" : vector(-5, -65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o155", { "bottomCenter" : vector(-5, -55, 154) * millimeter, "topCenter" : vector(-5, -55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o156", { "bottomCenter" : vector(-5, -45, 154) * millimeter, "topCenter" : vector(-5, -45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o157", { "bottomCenter" : vector(-5, -35, 154) * millimeter, "topCenter" : vector(-5, -35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o158", { "bottomCenter" : vector(-5, -25, 154) * millimeter, "topCenter" : vector(-5, -25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o159", { "bottomCenter" : vector(-5, -15, 154) * millimeter, "topCenter" : vector(-5, -15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o160", { "bottomCenter" : vector(-5, -5, 154) * millimeter, "topCenter" : vector(-5, -5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o161", { "bottomCenter" : vector(-5, 5, 154) * millimeter, "topCenter" : vector(-5, 5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o162", { "bottomCenter" : vector(-5, 15, 154) * millimeter, "topCenter" : vector(-5, 15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o163", { "bottomCenter" : vector(-5, 25, 154) * millimeter, "topCenter" : vector(-5, 25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o164", { "bottomCenter" : vector(-5, 35, 154) * millimeter, "topCenter" : vector(-5, 35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o165", { "bottomCenter" : vector(5, -65, 154) * millimeter, "topCenter" : vector(5, -65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o166", { "bottomCenter" : vector(5, -55, 154) * millimeter, "topCenter" : vector(5, -55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o167", { "bottomCenter" : vector(5, -45, 154) * millimeter, "topCenter" : vector(5, -45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o168", { "bottomCenter" : vector(5, -35, 154) * millimeter, "topCenter" : vector(5, -35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o169", { "bottomCenter" : vector(5, -25, 154) * millimeter, "topCenter" : vector(5, -25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o170", { "bottomCenter" : vector(5, -15, 154) * millimeter, "topCenter" : vector(5, -15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o171", { "bottomCenter" : vector(5, -5, 154) * millimeter, "topCenter" : vector(5, -5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o172", { "bottomCenter" : vector(5, 5, 154) * millimeter, "topCenter" : vector(5, 5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o173", { "bottomCenter" : vector(5, 15, 154) * millimeter, "topCenter" : vector(5, 15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o174", { "bottomCenter" : vector(5, 25, 154) * millimeter, "topCenter" : vector(5, 25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o175", { "bottomCenter" : vector(5, 35, 154) * millimeter, "topCenter" : vector(5, 35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o176", { "bottomCenter" : vector(15, -65, 154) * millimeter, "topCenter" : vector(15, -65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o177", { "bottomCenter" : vector(15, -55, 154) * millimeter, "topCenter" : vector(15, -55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o178", { "bottomCenter" : vector(15, -45, 154) * millimeter, "topCenter" : vector(15, -45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o179", { "bottomCenter" : vector(15, -35, 154) * millimeter, "topCenter" : vector(15, -35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o180", { "bottomCenter" : vector(15, -25, 154) * millimeter, "topCenter" : vector(15, -25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o181", { "bottomCenter" : vector(15, -15, 154) * millimeter, "topCenter" : vector(15, -15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o182", { "bottomCenter" : vector(15, -5, 154) * millimeter, "topCenter" : vector(15, -5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o183", { "bottomCenter" : vector(15, 5, 154) * millimeter, "topCenter" : vector(15, 5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o184", { "bottomCenter" : vector(15, 15, 154) * millimeter, "topCenter" : vector(15, 15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o185", { "bottomCenter" : vector(15, 25, 154) * millimeter, "topCenter" : vector(15, 25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o186", { "bottomCenter" : vector(15, 35, 154) * millimeter, "topCenter" : vector(15, 35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o187", { "bottomCenter" : vector(25, -65, 154) * millimeter, "topCenter" : vector(25, -65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o188", { "bottomCenter" : vector(25, -55, 154) * millimeter, "topCenter" : vector(25, -55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o189", { "bottomCenter" : vector(25, -45, 154) * millimeter, "topCenter" : vector(25, -45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o190", { "bottomCenter" : vector(25, -35, 154) * millimeter, "topCenter" : vector(25, -35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o191", { "bottomCenter" : vector(25, -25, 154) * millimeter, "topCenter" : vector(25, -25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o192", { "bottomCenter" : vector(25, -15, 154) * millimeter, "topCenter" : vector(25, -15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o193", { "bottomCenter" : vector(25, -5, 154) * millimeter, "topCenter" : vector(25, -5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o194", { "bottomCenter" : vector(25, 5, 154) * millimeter, "topCenter" : vector(25, 5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o195", { "bottomCenter" : vector(25, 15, 154) * millimeter, "topCenter" : vector(25, 15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o196", { "bottomCenter" : vector(25, 25, 154) * millimeter, "topCenter" : vector(25, 25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o197", { "bottomCenter" : vector(25, 35, 154) * millimeter, "topCenter" : vector(25, 35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o198", { "bottomCenter" : vector(35, -65, 154) * millimeter, "topCenter" : vector(35, -65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o199", { "bottomCenter" : vector(35, -55, 154) * millimeter, "topCenter" : vector(35, -55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o200", { "bottomCenter" : vector(35, -45, 154) * millimeter, "topCenter" : vector(35, -45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o201", { "bottomCenter" : vector(35, -35, 154) * millimeter, "topCenter" : vector(35, -35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o202", { "bottomCenter" : vector(35, -25, 154) * millimeter, "topCenter" : vector(35, -25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o203", { "bottomCenter" : vector(35, -15, 154) * millimeter, "topCenter" : vector(35, -15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o204", { "bottomCenter" : vector(35, -5, 154) * millimeter, "topCenter" : vector(35, -5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o205", { "bottomCenter" : vector(35, 5, 154) * millimeter, "topCenter" : vector(35, 5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o206", { "bottomCenter" : vector(35, 15, 154) * millimeter, "topCenter" : vector(35, 15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o207", { "bottomCenter" : vector(35, 25, 154) * millimeter, "topCenter" : vector(35, 25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o208", { "bottomCenter" : vector(35, 35, 154) * millimeter, "topCenter" : vector(35, 35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o209", { "bottomCenter" : vector(35, 45, 154) * millimeter, "topCenter" : vector(35, 45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o210", { "bottomCenter" : vector(35, 55, 154) * millimeter, "topCenter" : vector(35, 55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o211", { "bottomCenter" : vector(35, 65, 154) * millimeter, "topCenter" : vector(35, 65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o212", { "bottomCenter" : vector(45, -65, 154) * millimeter, "topCenter" : vector(45, -65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o213", { "bottomCenter" : vector(45, -55, 154) * millimeter, "topCenter" : vector(45, -55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o214", { "bottomCenter" : vector(45, -45, 154) * millimeter, "topCenter" : vector(45, -45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o215", { "bottomCenter" : vector(45, -35, 154) * millimeter, "topCenter" : vector(45, -35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o216", { "bottomCenter" : vector(45, -25, 154) * millimeter, "topCenter" : vector(45, -25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o217", { "bottomCenter" : vector(45, -15, 154) * millimeter, "topCenter" : vector(45, -15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o218", { "bottomCenter" : vector(45, -5, 154) * millimeter, "topCenter" : vector(45, -5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o219", { "bottomCenter" : vector(45, 5, 154) * millimeter, "topCenter" : vector(45, 5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o220", { "bottomCenter" : vector(45, 15, 154) * millimeter, "topCenter" : vector(45, 15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o221", { "bottomCenter" : vector(45, 25, 154) * millimeter, "topCenter" : vector(45, 25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o222", { "bottomCenter" : vector(45, 35, 154) * millimeter, "topCenter" : vector(45, 35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o223", { "bottomCenter" : vector(45, 45, 154) * millimeter, "topCenter" : vector(45, 45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o224", { "bottomCenter" : vector(45, 55, 154) * millimeter, "topCenter" : vector(45, 55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o225", { "bottomCenter" : vector(45, 65, 154) * millimeter, "topCenter" : vector(45, 65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o226", { "bottomCenter" : vector(55, -65, 154) * millimeter, "topCenter" : vector(55, -65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o227", { "bottomCenter" : vector(55, -55, 154) * millimeter, "topCenter" : vector(55, -55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o228", { "bottomCenter" : vector(55, -45, 154) * millimeter, "topCenter" : vector(55, -45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o229", { "bottomCenter" : vector(55, -35, 154) * millimeter, "topCenter" : vector(55, -35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o230", { "bottomCenter" : vector(55, -25, 154) * millimeter, "topCenter" : vector(55, -25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o231", { "bottomCenter" : vector(55, -15, 154) * millimeter, "topCenter" : vector(55, -15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o232", { "bottomCenter" : vector(55, -5, 154) * millimeter, "topCenter" : vector(55, -5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o233", { "bottomCenter" : vector(55, 5, 154) * millimeter, "topCenter" : vector(55, 5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o234", { "bottomCenter" : vector(55, 15, 154) * millimeter, "topCenter" : vector(55, 15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o235", { "bottomCenter" : vector(55, 25, 154) * millimeter, "topCenter" : vector(55, 25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o236", { "bottomCenter" : vector(55, 35, 154) * millimeter, "topCenter" : vector(55, 35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o237", { "bottomCenter" : vector(55, 45, 154) * millimeter, "topCenter" : vector(55, 45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o238", { "bottomCenter" : vector(55, 55, 154) * millimeter, "topCenter" : vector(55, 55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o239", { "bottomCenter" : vector(55, 65, 154) * millimeter, "topCenter" : vector(55, 65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o240", { "bottomCenter" : vector(65, -65, 154) * millimeter, "topCenter" : vector(65, -65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o241", { "bottomCenter" : vector(65, -55, 154) * millimeter, "topCenter" : vector(65, -55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o242", { "bottomCenter" : vector(65, -45, 154) * millimeter, "topCenter" : vector(65, -45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o243", { "bottomCenter" : vector(65, -35, 154) * millimeter, "topCenter" : vector(65, -35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o244", { "bottomCenter" : vector(65, -25, 154) * millimeter, "topCenter" : vector(65, -25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o245", { "bottomCenter" : vector(65, -15, 154) * millimeter, "topCenter" : vector(65, -15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o246", { "bottomCenter" : vector(65, -5, 154) * millimeter, "topCenter" : vector(65, -5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o247", { "bottomCenter" : vector(65, 5, 154) * millimeter, "topCenter" : vector(65, 5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o248", { "bottomCenter" : vector(65, 15, 154) * millimeter, "topCenter" : vector(65, 15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o249", { "bottomCenter" : vector(65, 25, 154) * millimeter, "topCenter" : vector(65, 25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o250", { "bottomCenter" : vector(65, 35, 154) * millimeter, "topCenter" : vector(65, 35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o251", { "bottomCenter" : vector(65, 45, 154) * millimeter, "topCenter" : vector(65, 45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o252", { "bottomCenter" : vector(65, 55, 154) * millimeter, "topCenter" : vector(65, 55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o253", { "bottomCenter" : vector(65, 65, 154) * millimeter, "topCenter" : vector(65, 65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o254", { "bottomCenter" : vector(75, -65, 154) * millimeter, "topCenter" : vector(75, -65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o255", { "bottomCenter" : vector(75, -55, 154) * millimeter, "topCenter" : vector(75, -55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o256", { "bottomCenter" : vector(75, -45, 154) * millimeter, "topCenter" : vector(75, -45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o257", { "bottomCenter" : vector(75, -35, 154) * millimeter, "topCenter" : vector(75, -35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o258", { "bottomCenter" : vector(75, -25, 154) * millimeter, "topCenter" : vector(75, -25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o259", { "bottomCenter" : vector(75, -15, 154) * millimeter, "topCenter" : vector(75, -15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o260", { "bottomCenter" : vector(75, -5, 154) * millimeter, "topCenter" : vector(75, -5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o261", { "bottomCenter" : vector(75, 5, 154) * millimeter, "topCenter" : vector(75, 5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o262", { "bottomCenter" : vector(75, 15, 154) * millimeter, "topCenter" : vector(75, 15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o263", { "bottomCenter" : vector(75, 25, 154) * millimeter, "topCenter" : vector(75, 25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o264", { "bottomCenter" : vector(75, 35, 154) * millimeter, "topCenter" : vector(75, 35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o265", { "bottomCenter" : vector(75, 45, 154) * millimeter, "topCenter" : vector(75, 45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o266", { "bottomCenter" : vector(75, 55, 154) * millimeter, "topCenter" : vector(75, 55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o267", { "bottomCenter" : vector(75, 65, 154) * millimeter, "topCenter" : vector(75, 65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o268", { "bottomCenter" : vector(85, -65, 154) * millimeter, "topCenter" : vector(85, -65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o269", { "bottomCenter" : vector(85, -55, 154) * millimeter, "topCenter" : vector(85, -55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o270", { "bottomCenter" : vector(85, -45, 154) * millimeter, "topCenter" : vector(85, -45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o271", { "bottomCenter" : vector(85, -35, 154) * millimeter, "topCenter" : vector(85, -35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o272", { "bottomCenter" : vector(85, -25, 154) * millimeter, "topCenter" : vector(85, -25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o273", { "bottomCenter" : vector(85, -15, 154) * millimeter, "topCenter" : vector(85, -15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o274", { "bottomCenter" : vector(85, -5, 154) * millimeter, "topCenter" : vector(85, -5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o275", { "bottomCenter" : vector(85, 5, 154) * millimeter, "topCenter" : vector(85, 5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o276", { "bottomCenter" : vector(85, 15, 154) * millimeter, "topCenter" : vector(85, 15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o277", { "bottomCenter" : vector(85, 25, 154) * millimeter, "topCenter" : vector(85, 25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o278", { "bottomCenter" : vector(85, 35, 154) * millimeter, "topCenter" : vector(85, 35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o279", { "bottomCenter" : vector(85, 45, 154) * millimeter, "topCenter" : vector(85, 45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o280", { "bottomCenter" : vector(85, 55, 154) * millimeter, "topCenter" : vector(85, 55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o281", { "bottomCenter" : vector(85, 65, 154) * millimeter, "topCenter" : vector(85, 65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o282", { "bottomCenter" : vector(95, -65, 154) * millimeter, "topCenter" : vector(95, -65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o283", { "bottomCenter" : vector(95, -55, 154) * millimeter, "topCenter" : vector(95, -55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o284", { "bottomCenter" : vector(95, -45, 154) * millimeter, "topCenter" : vector(95, -45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o285", { "bottomCenter" : vector(95, -35, 154) * millimeter, "topCenter" : vector(95, -35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o286", { "bottomCenter" : vector(95, -25, 154) * millimeter, "topCenter" : vector(95, -25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o287", { "bottomCenter" : vector(95, -15, 154) * millimeter, "topCenter" : vector(95, -15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o288", { "bottomCenter" : vector(95, -5, 154) * millimeter, "topCenter" : vector(95, -5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o289", { "bottomCenter" : vector(95, 5, 154) * millimeter, "topCenter" : vector(95, 5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o290", { "bottomCenter" : vector(95, 15, 154) * millimeter, "topCenter" : vector(95, 15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o291", { "bottomCenter" : vector(95, 25, 154) * millimeter, "topCenter" : vector(95, 25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o292", { "bottomCenter" : vector(95, 35, 154) * millimeter, "topCenter" : vector(95, 35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o293", { "bottomCenter" : vector(95, 45, 154) * millimeter, "topCenter" : vector(95, 45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o294", { "bottomCenter" : vector(95, 55, 154) * millimeter, "topCenter" : vector(95, 55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o295", { "bottomCenter" : vector(95, 65, 154) * millimeter, "topCenter" : vector(95, 65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o296", { "bottomCenter" : vector(105, -65, 154) * millimeter, "topCenter" : vector(105, -65, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o297", { "bottomCenter" : vector(105, -55, 154) * millimeter, "topCenter" : vector(105, -55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o298", { "bottomCenter" : vector(105, -45, 154) * millimeter, "topCenter" : vector(105, -45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o299", { "bottomCenter" : vector(105, -35, 154) * millimeter, "topCenter" : vector(105, -35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o300", { "bottomCenter" : vector(105, -25, 154) * millimeter, "topCenter" : vector(105, -25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o301", { "bottomCenter" : vector(105, -15, 154) * millimeter, "topCenter" : vector(105, -15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o302", { "bottomCenter" : vector(105, -5, 154) * millimeter, "topCenter" : vector(105, -5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o303", { "bottomCenter" : vector(105, 5, 154) * millimeter, "topCenter" : vector(105, 5, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o304", { "bottomCenter" : vector(105, 15, 154) * millimeter, "topCenter" : vector(105, 15, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o305", { "bottomCenter" : vector(105, 25, 154) * millimeter, "topCenter" : vector(105, 25, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o306", { "bottomCenter" : vector(105, 35, 154) * millimeter, "topCenter" : vector(105, 35, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o307", { "bottomCenter" : vector(105, 45, 154) * millimeter, "topCenter" : vector(105, 45, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o308", { "bottomCenter" : vector(105, 55, 154) * millimeter, "topCenter" : vector(105, 55, 159) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o309", { "bottomCenter" : vector(105, 65, 154) * millimeter, "topCenter" : vector(105, 65, 159) * millimeter, "radius" : 1.7 * millimeter });
    pgOp(context, C5 + "o310", vector(0, 0, 154) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[30, 60], [29.942, 60.585], [29.772, 61.148], [29.494, 61.667], [29.121, 62.121], [28.667, 62.494], [28.148, 62.772], [27.585, 62.942], [27, 63], [-27, 63], [-27.585, 62.942], [-28.148, 62.772], [-28.667, 62.494], [-29.121, 62.121], [-29.494, 61.667], [-29.772, 61.148], [-29.942, 60.585], [-30, 60], [-30, 50], [-29.942, 49.415], [-29.772, 48.852], [-29.494, 48.333], [-29.121, 47.879], [-28.667, 47.506], [-28.148, 47.228], [-27.585, 47.058], [-27, 47], [27, 47], [27.585, 47.058], [28.148, 47.228], [28.667, 47.506], [29.121, 47.879], [29.494, 48.333], [29.772, 48.852], [29.942, 49.415], [30, 50]], 5);
    fCylinder(context, C5 + "o311", { "bottomCenter" : vector(102, 79.1, 177) * millimeter, "topCenter" : vector(102, 83.5, 177) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Abziehen Stufe 5";
    cutAll(context, id + "pkAufsatz_x5", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]), qCreatedBy(C5, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]), "Elektronik-Aufsatz 67 hoch (neu, Deckel-Rahmen tauschbar)", color(0.8, 0.76, 0.66));
}

function pk_pkRahmen(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkRahmen_a0";
    pgOp(context, A0 + "s0", vector(0, 0, 222) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[123, 74.5], [122.846, 76.061], [122.391, 77.561], [121.652, 78.945], [120.657, 80.157], [119.445, 81.152], [118.061, 81.891], [116.561, 82.346], [115, 82.5], [-115, 82.5], [-116.561, 82.346], [-118.061, 81.891], [-119.445, 81.152], [-120.657, 80.157], [-121.652, 78.945], [-122.391, 77.561], [-122.846, 76.061], [-123, 74.5], [-123, -74.5], [-122.846, -76.061], [-122.391, -77.561], [-121.652, -78.945], [-120.657, -80.157], [-119.445, -81.152], [-118.061, -81.891], [-116.561, -82.346], [-115, -82.5], [115, -82.5], [116.561, -82.346], [118.061, -81.891], [119.445, -81.152], [120.657, -80.157], [121.652, -78.945], [122.391, -77.561], [122.846, -76.061], [123, -74.5]], 2.4);
    pgOp(context, A0 + "s1", vector(0, 0, 218) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[120.2, 74.5], [120.1, 75.514], [119.804, 76.49], [119.324, 77.389], [118.677, 78.177], [117.889, 78.824], [116.99, 79.304], [116.014, 79.6], [115, 79.7], [-115, 79.7], [-116.014, 79.6], [-116.99, 79.304], [-117.889, 78.824], [-118.677, 78.177], [-119.324, 77.389], [-119.804, 76.49], [-120.1, 75.514], [-120.2, 74.5], [-120.2, -74.5], [-120.1, -75.514], [-119.804, -76.49], [-119.324, -77.389], [-118.677, -78.177], [-117.889, -78.824], [-116.99, -79.304], [-116.014, -79.6], [-115, -79.7], [115, -79.7], [116.014, -79.6], [116.99, -79.304], [117.889, -78.824], [118.677, -78.177], [119.324, -77.389], [119.804, -76.49], [120.1, -75.514], [120.2, -74.5]], 4.01);
    fCuboid(context, A0 + "s2", { "corner1" : vector(-99.8, -79.7, 201.05) * millimeter, "corner2" : vector(89, 74.2, 203.05) * millimeter });
    fCuboid(context, A0 + "s3", { "corner1" : vector(-99.8, -79.7, 201.05) * millimeter, "corner2" : vector(-97.8, 74.2, 222.01) * millimeter });
    fCuboid(context, A0 + "s4", { "corner1" : vector(87, -79.7, 201.05) * millimeter, "corner2" : vector(89, 74.2, 222.01) * millimeter });
    fCuboid(context, A0 + "s5", { "corner1" : vector(-99.8, 72.2, 201.05) * millimeter, "corner2" : vector(89, 74.2, 222.01) * millimeter });
    fCuboid(context, A0 + "s6", { "corner1" : vector(-76.6, -79.7, 199.4) * millimeter, "corner2" : vector(-44.6, -71.5, 207.9) * millimeter });
    fCuboid(context, A0 + "s7", { "corner1" : vector(23.4, -79.7, 199.4) * millimeter, "corner2" : vector(55.4, -71.5, 207.9) * millimeter });
    fCuboid(context, A0 + "s8", { "corner1" : vector(-42.6, 67.6, 218.4) * millimeter, "corner2" : vector(-18.6, 72.21, 221.4) * millimeter });
    fCuboid(context, A0 + "s9", { "corner1" : vector(-2.6, 67.6, 218.4) * millimeter, "corner2" : vector(21.4, 72.21, 221.4) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkRahmen_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkRahmen_c1";
    pgOp(context, C1 + "o0", vector(0, 0, 217) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[118.2, 76.7], [118.181, 76.895], [118.124, 77.083], [118.031, 77.256], [117.907, 77.407], [117.756, 77.531], [117.583, 77.624], [117.395, 77.681], [117.2, 77.7], [-117.2, 77.7], [-117.395, 77.681], [-117.583, 77.624], [-117.756, 77.531], [-117.907, 77.407], [-118.031, 77.256], [-118.124, 77.083], [-118.181, 76.895], [-118.2, 76.7], [-118.2, -76.7], [-118.181, -76.895], [-118.124, -77.083], [-118.031, -77.256], [-117.907, -77.407], [-117.756, -77.531], [-117.583, -77.624], [-117.395, -77.681], [-117.2, -77.7], [117.2, -77.7], [117.395, -77.681], [117.583, -77.624], [117.756, -77.531], [117.907, -77.407], [118.031, -77.256], [118.124, -77.083], [118.181, -76.895], [118.2, -76.7]], 5);
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(-116.6, -76.1, 217) * millimeter, "topCenter" : vector(-116.6, -76.1, 222) * millimeter, "radius" : 7.1 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(-116.6, 76.1, 217) * millimeter, "topCenter" : vector(-116.6, 76.1, 222) * millimeter, "radius" : 7.1 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(116.6, -76.1, 217) * millimeter, "topCenter" : vector(116.6, -76.1, 222) * millimeter, "radius" : 7.1 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(116.6, 76.1, 217) * millimeter, "topCenter" : vector(116.6, 76.1, 222) * millimeter, "radius" : 7.1 * millimeter });
    pgOp(context, C1 + "o5", vector(0, 0, 221.5) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[87, 69.2], [86.942, 69.785], [86.772, 70.348], [86.494, 70.867], [86.121, 71.321], [85.667, 71.694], [85.148, 71.972], [84.585, 72.142], [84, 72.2], [-94.8, 72.2], [-95.385, 72.142], [-95.948, 71.972], [-96.467, 71.694], [-96.921, 71.321], [-97.294, 70.867], [-97.572, 70.348], [-97.742, 69.785], [-97.8, 69.2], [-97.8, -76.3], [-97.742, -76.885], [-97.572, -77.448], [-97.294, -77.967], [-96.921, -78.421], [-96.467, -78.794], [-95.948, -79.072], [-95.385, -79.242], [-94.8, -79.3], [84, -79.3], [84.585, -79.242], [85.148, -79.072], [85.667, -78.794], [86.121, -78.421], [86.494, -77.967], [86.772, -77.448], [86.942, -76.885], [87, -76.3]], 3.9);
    fCuboid(context, C1 + "o6", { "corner1" : vector(-97.8, -81.5, 217) * millimeter, "corner2" : vector(87, -70.5, 222.01) * millimeter });
    fCuboid(context, C1 + "o7", { "corner1" : vector(-30.6, 71.2, 222.9) * millimeter, "corner2" : vector(9.4, 81.2, 225.4) * millimeter });
    fCuboid(context, C1 + "o8", { "corner1" : vector(59.4, -78.7, 200.05) * millimeter, "corner2" : vector(86, -56.5, 204.05) * millimeter });
    fCuboid(context, C1 + "o9", { "corner1" : vector(-76.1, -71.8, 200.05) * millimeter, "corner2" : vector(-45.1, -69.2, 204.05) * millimeter });
    fCuboid(context, C1 + "o10", { "corner1" : vector(23.9, -71.8, 200.05) * millimeter, "corner2" : vector(54.9, -69.2, 204.05) * millimeter });
    fCylinder(context, C1 + "o11", { "bottomCenter" : vector(-106, -71, 221) * millimeter, "topCenter" : vector(-106, -71, 225.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o12", { "bottomCenter" : vector(-106, 71, 221) * millimeter, "topCenter" : vector(-106, 71, 225.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o13", { "bottomCenter" : vector(106, -71, 221) * millimeter, "topCenter" : vector(106, -71, 225.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o14", { "bottomCenter" : vector(106, 71, 221) * millimeter, "topCenter" : vector(106, 71, 225.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o15", { "bottomCenter" : vector(-68.6, -80.7, 206.9) * millimeter, "topCenter" : vector(-68.6, -70.5, 206.9) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o16", { "bottomCenter" : vector(-52.6, -80.7, 206.9) * millimeter, "topCenter" : vector(-52.6, -70.5, 206.9) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o17", { "bottomCenter" : vector(31.4, -80.7, 206.9) * millimeter, "topCenter" : vector(31.4, -70.5, 206.9) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o18", { "bottomCenter" : vector(47.4, -80.7, 206.9) * millimeter, "topCenter" : vector(47.4, -70.5, 206.9) * millimeter, "radius" : 1.3 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkRahmen_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Deckel-Rahmen mit Mulde (Tauschteil, Display-Klappe)", color(0.87, 0.81, 0.69));
}

function pk_pkKlappeAuf(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkKlappeAuf_a0";
    pgOp(context, A0 + "s0", vector(0, -75.5, 286.9) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[86.4, 68.6], [86.342, 69.185], [86.172, 69.748], [85.894, 70.267], [85.521, 70.721], [85.067, 71.094], [84.548, 71.372], [83.985, 71.542], [83.4, 71.6], [-94.2, 71.6], [-94.785, 71.542], [-95.348, 71.372], [-95.867, 71.094], [-96.321, 70.721], [-96.694, 70.267], [-96.972, 69.748], [-97.142, 69.185], [-97.2, 68.6], [-97.2, -67.5], [-97.142, -68.085], [-96.972, -68.648], [-96.694, -69.167], [-96.321, -69.621], [-95.867, -69.994], [-95.348, -70.272], [-94.785, -70.442], [-94.2, -70.5], [83.4, -70.5], [83.985, -70.442], [84.548, -70.272], [85.067, -69.994], [85.521, -69.621], [85.894, -69.167], [86.172, -68.648], [86.342, -68.085], [86.4, -67.5]], 3);
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-94.2, -70.5, 216.4) * millimeter, "topCenter" : vector(83.4, -70.5, 216.4) * millimeter, "radius" : 8 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkKlappeAuf_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkKlappeAuf_c1";
    fCuboid(context, C1 + "o0", { "corner1" : vector(-98.2, -75.5, 207.4) * millimeter, "corner2" : vector(87.4, -61.5, 225.4) * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkKlappeAuf_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "pkKlappeAuf_a2";
    fCuboid(context, A2 + "s0", { "corner1" : vector(-82, -75.51, 346.4) * millimeter, "corner2" : vector(60.8, -71, 347.6) * millimeter });
    fCuboid(context, A2 + "s1", { "corner1" : vector(-82, -75.51, 244.4) * millimeter, "corner2" : vector(60.8, -71, 245.6) * millimeter });
    fCuboid(context, A2 + "s2", { "corner1" : vector(-95.2, -75.51, 257.6) * millimeter, "corner2" : vector(-94, -71, 334.4) * millimeter });
    fCuboid(context, A2 + "s3", { "corner1" : vector(72.8, -75.51, 257.6) * millimeter, "corner2" : vector(74, -71, 334.4) * millimeter });
    fCylinder(context, A2 + "s4", { "bottomCenter" : vector(-89.05, -69.5, 238.52) * millimeter, "topCenter" : vector(-89.05, -75.51, 238.52) * millimeter, "radius" : 3.5 * millimeter });
    fCylinder(context, A2 + "s5", { "bottomCenter" : vector(-89.05, -69.5, 353.48) * millimeter, "topCenter" : vector(-89.05, -75.51, 353.48) * millimeter, "radius" : 3.5 * millimeter });
    fCylinder(context, A2 + "s6", { "bottomCenter" : vector(67.85, -69.5, 238.52) * millimeter, "topCenter" : vector(67.85, -75.51, 238.52) * millimeter, "radius" : 3.5 * millimeter });
    fCylinder(context, A2 + "s7", { "bottomCenter" : vector(67.85, -69.5, 353.48) * millimeter, "topCenter" : vector(67.85, -75.51, 353.48) * millimeter, "radius" : 3.5 * millimeter });
    fCuboid(context, A2 + "s8", { "corner1" : vector(-75.6, -75.51, 221.9) * millimeter, "corner2" : vector(-45.6, -71.5, 232.4) * millimeter });
    fCuboid(context, A2 + "s9", { "corner1" : vector(24.4, -75.51, 221.9) * millimeter, "corner2" : vector(54.4, -71.5, 232.4) * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "pkKlappeAuf_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 3";
    const C3 = id + "pkKlappeAuf_c3";
    pgOp(context, C3 + "o0", vector(0, -74.5, 286.9) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[67.505, 52.06], [67.486, 52.255], [67.429, 52.443], [67.336, 52.616], [67.212, 52.767], [67.061, 52.891], [66.888, 52.984], [66.7, 53.041], [66.505, 53.06], [-87.705, 53.06], [-87.9, 53.041], [-88.088, 52.984], [-88.261, 52.891], [-88.412, 52.767], [-88.536, 52.616], [-88.629, 52.443], [-88.686, 52.255], [-88.705, 52.06], [-88.705, -33.86], [-88.686, -34.055], [-88.629, -34.243], [-88.536, -34.416], [-88.412, -34.567], [-88.261, -34.691], [-88.088, -34.784], [-87.9, -34.841], [-87.705, -34.86], [66.505, -34.86], [66.7, -34.841], [66.888, -34.784], [67.061, -34.691], [67.212, -34.567], [67.336, -34.416], [67.429, -34.243], [67.486, -34.055], [67.505, -33.86]], 5);
    fCylinder(context, C3 + "o1", { "bottomCenter" : vector(-89.05, -68.5, 238.52) * millimeter, "topCenter" : vector(-89.05, -77.7, 238.52) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C3 + "o2", { "bottomCenter" : vector(-89.05, -68.5, 353.48) * millimeter, "topCenter" : vector(-89.05, -77.7, 353.48) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C3 + "o3", { "bottomCenter" : vector(67.85, -68.5, 238.52) * millimeter, "topCenter" : vector(67.85, -77.7, 238.52) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C3 + "o4", { "bottomCenter" : vector(67.85, -68.5, 353.48) * millimeter, "topCenter" : vector(67.85, -77.7, 353.48) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C3 + "o5", { "bottomCenter" : vector(-68.6, -70.5, 227.9) * millimeter, "topCenter" : vector(-68.6, -74.9, 227.9) * millimeter, "radius" : 2 * millimeter });
    fCylinder(context, C3 + "o6", { "bottomCenter" : vector(-52.6, -70.5, 227.9) * millimeter, "topCenter" : vector(-52.6, -74.9, 227.9) * millimeter, "radius" : 2 * millimeter });
    fCylinder(context, C3 + "o7", { "bottomCenter" : vector(31.4, -70.5, 227.9) * millimeter, "topCenter" : vector(31.4, -74.9, 227.9) * millimeter, "radius" : 2 * millimeter });
    fCylinder(context, C3 + "o8", { "bottomCenter" : vector(47.4, -70.5, 227.9) * millimeter, "topCenter" : vector(47.4, -74.9, 227.9) * millimeter, "radius" : 2 * millimeter });
    prog[] = "Abziehen Stufe 3";
    cutAll(context, id + "pkKlappeAuf_x3", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), qCreatedBy(C3, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), "Display-Klappe (Druckteil, Waveshare 7HP-CAPQLED) (offen 90°)", color(0.93, 0.9, 0.84));
}

function pk_pkScharnier1Auf(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkScharnier1Auf_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-75.6, -70.5, 216.4) * millimeter, "topCenter" : vector(-45.6, -70.5, 216.4) * millimeter, "radius" : 5 * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(-75.6, -70.5, 215.4) * millimeter, "corner2" : vector(-45.6, -55.5, 217.4) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(-75.6, -71.5, 216.4) * millimeter, "corner2" : vector(-45.6, -69.5, 231.4) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkScharnier1Auf_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Reibscharnier 1 (Platzhalter, Konstantmoment, gekauft) (offen 90°)", color(0.55, 0.57, 0.6));
}

function pk_pkScharnier2Auf(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkScharnier2Auf_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(24.4, -70.5, 216.4) * millimeter, "topCenter" : vector(54.4, -70.5, 216.4) * millimeter, "radius" : 5 * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(24.4, -70.5, 215.4) * millimeter, "corner2" : vector(54.4, -55.5, 217.4) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(24.4, -71.5, 216.4) * millimeter, "corner2" : vector(54.4, -69.5, 231.4) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkScharnier2Auf_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Reibscharnier 2 (Platzhalter, Konstantmoment, gekauft) (offen 90°)", color(0.55, 0.57, 0.6));
}

function pk_pkDisplayAuf(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkDisplayAuf_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-93.6, -75.5, 246) * millimeter, "corner2" : vector(72.4, -69.5, 346) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(-93.05, -69.51, 242.5) * millimeter, "corner2" : vector(71.85, -67.9, 349.5) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(-87.05, -67.91, 246.5) * millimeter, "corner2" : vector(67.85, -60.9, 345.5) * millimeter });
    fCuboid(context, A0 + "s3", { "corner1" : vector(-96.05, -67.91, 266) * millimeter, "corner2" : vector(-93.04, -63.9, 326) * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(-89.05, -67.9, 238.52) * millimeter, "topCenter" : vector(-89.05, -69.5, 238.52) * millimeter, "radius" : 3.5 * millimeter });
    fCuboid(context, A0 + "s5", { "corner1" : vector(-92.55, -69.5, 238.52) * millimeter, "corner2" : vector(-85.55, -67.9, 243.5) * millimeter });
    fCylinder(context, A0 + "s6", { "bottomCenter" : vector(-89.05, -67.9, 353.48) * millimeter, "topCenter" : vector(-89.05, -69.5, 353.48) * millimeter, "radius" : 3.5 * millimeter });
    fCuboid(context, A0 + "s7", { "corner1" : vector(-92.55, -69.5, 348.5) * millimeter, "corner2" : vector(-85.55, -67.9, 353.48) * millimeter });
    fCylinder(context, A0 + "s8", { "bottomCenter" : vector(67.85, -67.9, 238.52) * millimeter, "topCenter" : vector(67.85, -69.5, 238.52) * millimeter, "radius" : 3.5 * millimeter });
    fCuboid(context, A0 + "s9", { "corner1" : vector(64.35, -69.5, 238.52) * millimeter, "corner2" : vector(71.35, -67.9, 243.5) * millimeter });
    fCylinder(context, A0 + "s10", { "bottomCenter" : vector(67.85, -67.9, 353.48) * millimeter, "topCenter" : vector(67.85, -69.5, 353.48) * millimeter, "radius" : 3.5 * millimeter });
    fCuboid(context, A0 + "s11", { "corner1" : vector(64.35, -69.5, 348.5) * millimeter, "corner2" : vector(71.35, -67.9, 353.48) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkDisplayAuf_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkDisplayAuf_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-89.05, -66.9, 238.52) * millimeter, "topCenter" : vector(-89.05, -70.5, 238.52) * millimeter, "radius" : 1.6 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(-89.05, -66.9, 353.48) * millimeter, "topCenter" : vector(-89.05, -70.5, 353.48) * millimeter, "radius" : 1.6 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(67.85, -66.9, 238.52) * millimeter, "topCenter" : vector(67.85, -70.5, 238.52) * millimeter, "radius" : 1.6 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(67.85, -66.9, 353.48) * millimeter, "topCenter" : vector(67.85, -70.5, 353.48) * millimeter, "radius" : 1.6 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkDisplayAuf_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Waveshare 7HP-CAPQLED (Dummy, Dicke angenommen) (offen 90°)", color(0.12, 0.12, 0.14));
}

function pk_pkDisplaySteckerAuf(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkDisplaySteckerAuf_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(69.85, -70.65, 321.5) * millimeter, "corner2" : vector(84.85, -58.65, 343.5) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(69.85, -68.65, 308) * millimeter, "corner2" : vector(81.85, -60.65, 319) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(69.85, -68.65, 293) * millimeter, "corner2" : vector(81.85, -60.65, 304) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkDisplaySteckerAuf_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Display-Stecker HDMI / Touch-USB / Power-USB, 90° gewinkelt nach vorn (offen 90°)", color(0.3, 0.3, 0.3));
}

function pk_pkWandler5V(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkWandler5V_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(35, 38, 158) * millimeter, "corner2" : vector(90, 73, 180) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(5, 43, 162) * millimeter, "corner2" : vector(35.01, 68, 174) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkWandler5V_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "5-V-Wandler 2 x USB (Platzhalter 55 x 35 x 22, Pi + Display)", color(0.2, 0.4, 0.2));
}

function pk_pkBuchse12V(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkBuchse12V_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(102, 58.1, 177) * millimeter, "topCenter" : vector(102, 80.1, 177) * millimeter, "radius" : 6 * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(98, 50.1, 173) * millimeter, "corner2" : vector(106, 58.11, 181) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkBuchse12V_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "12-V-Einbaubuchse 5,5/2,1 (Platzhalter, Aufsatz-Rückwand)", color(0.15, 0.15, 0.15));
}

function pk_pkQVLPlatte(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkQVLPlatte_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-104.5, -26, 20.35) * millimeter, "corner2" : vector(-15.5, -20, 103.65) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(-86, -31, 20.35) * millimeter, "corner2" : vector(-34, -25.99, 23.35) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(-86, -31, 100.65) * millimeter, "corner2" : vector(-34, -25.99, 103.65) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkQVLPlatte_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkQVLPlatte_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-60, -19, 62) * millimeter, "topCenter" : vector(-60, -27, 62) * millimeter, "radius" : 11.2 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(-75.5, -19, 46.5) * millimeter, "topCenter" : vector(-75.5, -27, 46.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(-75.5, -22.8, 46.5) * millimeter, "topCenter" : vector(-75.5, -27, 46.5) * millimeter, "radius" : 3.2 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(-100, -19, 47) * millimeter, "topCenter" : vector(-100, -27, 47) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(-75.5, -19, 77.5) * millimeter, "topCenter" : vector(-75.5, -27, 77.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o5", { "bottomCenter" : vector(-75.5, -22.8, 77.5) * millimeter, "topCenter" : vector(-75.5, -27, 77.5) * millimeter, "radius" : 3.2 * millimeter });
    fCylinder(context, C1 + "o6", { "bottomCenter" : vector(-100, -19, 77) * millimeter, "topCenter" : vector(-100, -27, 77) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o7", { "bottomCenter" : vector(-44.5, -19, 46.5) * millimeter, "topCenter" : vector(-44.5, -27, 46.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o8", { "bottomCenter" : vector(-44.5, -22.8, 46.5) * millimeter, "topCenter" : vector(-44.5, -27, 46.5) * millimeter, "radius" : 3.2 * millimeter });
    fCylinder(context, C1 + "o9", { "bottomCenter" : vector(-20, -19, 47) * millimeter, "topCenter" : vector(-20, -27, 47) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o10", { "bottomCenter" : vector(-44.5, -19, 77.5) * millimeter, "topCenter" : vector(-44.5, -27, 77.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o11", { "bottomCenter" : vector(-44.5, -22.8, 77.5) * millimeter, "topCenter" : vector(-44.5, -27, 77.5) * millimeter, "radius" : 3.2 * millimeter });
    fCylinder(context, C1 + "o12", { "bottomCenter" : vector(-20, -19, 77) * millimeter, "topCenter" : vector(-20, -27, 77) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o13", { "bottomCenter" : vector(-86, -19, 28.5) * millimeter, "topCenter" : vector(-86, -27, 28.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o14", { "bottomCenter" : vector(-86, -19, 28.5) * millimeter, "topCenter" : vector(-86, -23.2, 28.5) * millimeter, "radius" : 3.2 * millimeter });
    fCylinder(context, C1 + "o15", { "bottomCenter" : vector(-86, -19, 95.5) * millimeter, "topCenter" : vector(-86, -27, 95.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o16", { "bottomCenter" : vector(-86, -19, 95.5) * millimeter, "topCenter" : vector(-86, -23.2, 95.5) * millimeter, "radius" : 3.2 * millimeter });
    fCylinder(context, C1 + "o17", { "bottomCenter" : vector(-60, -19, 28.5) * millimeter, "topCenter" : vector(-60, -27, 28.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o18", { "bottomCenter" : vector(-60, -19, 28.5) * millimeter, "topCenter" : vector(-60, -23.2, 28.5) * millimeter, "radius" : 3.2 * millimeter });
    fCylinder(context, C1 + "o19", { "bottomCenter" : vector(-60, -19, 95.5) * millimeter, "topCenter" : vector(-60, -27, 95.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o20", { "bottomCenter" : vector(-60, -19, 95.5) * millimeter, "topCenter" : vector(-60, -23.2, 95.5) * millimeter, "radius" : 3.2 * millimeter });
    fCylinder(context, C1 + "o21", { "bottomCenter" : vector(-34, -19, 28.5) * millimeter, "topCenter" : vector(-34, -27, 28.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o22", { "bottomCenter" : vector(-34, -19, 28.5) * millimeter, "topCenter" : vector(-34, -23.2, 28.5) * millimeter, "radius" : 3.2 * millimeter });
    fCylinder(context, C1 + "o23", { "bottomCenter" : vector(-34, -19, 95.5) * millimeter, "topCenter" : vector(-34, -27, 95.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o24", { "bottomCenter" : vector(-34, -19, 95.5) * millimeter, "topCenter" : vector(-34, -23.2, 95.5) * millimeter, "radius" : 3.2 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkQVLPlatte_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV L: QV-Rahmen v2 Bodenplatte (Anschlagleisten, 6 x M3 von hinten in die Ambosse)", color(0.93, 0.55, 0.2));
}

function pk_pkQVLAmbossO(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkQVLAmbossO_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-95.5, -60, 90.5) * millimeter, "corner2" : vector(-24.5, -26, 100.5) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(-95.5, -33.181, 86.5) * millimeter, "corner2" : vector(-85.5, -31.181, 90.51) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(-95.5, -50.819, 86.5) * millimeter, "corner2" : vector(-85.5, -48.819, 90.51) * millimeter });
    fCuboid(context, A0 + "s3", { "corner1" : vector(-34.5, -33.181, 86.5) * millimeter, "corner2" : vector(-24.5, -31.181, 90.51) * millimeter });
    fCuboid(context, A0 + "s4", { "corner1" : vector(-34.5, -50.819, 86.5) * millimeter, "corner2" : vector(-24.5, -48.819, 90.51) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkQVLAmbossO_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkQVLAmbossO_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-86, -25, 95.5) * millimeter, "topCenter" : vector(-86, -38, 95.5) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(-60, -25, 95.5) * millimeter, "topCenter" : vector(-60, -38, 95.5) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(-34, -25, 95.5) * millimeter, "topCenter" : vector(-34, -38, 95.5) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(-86, -25, 95.5) * millimeter, "topCenter" : vector(-86, -61, 95.5) * millimeter, "radius" : 1.3 * millimeter });
    fCuboid(context, C1 + "o4", { "corner1" : vector(-94, -30.681, 89.5) * millimeter, "corner2" : vector(-90, -28.881, 101.5) * millimeter });
    fCuboid(context, C1 + "o5", { "corner1" : vector(-94, -53.119, 89.5) * millimeter, "corner2" : vector(-90, -51.319, 101.5) * millimeter });
    fCylinder(context, C1 + "o6", { "bottomCenter" : vector(-34, -25, 95.5) * millimeter, "topCenter" : vector(-34, -61, 95.5) * millimeter, "radius" : 1.3 * millimeter });
    fCuboid(context, C1 + "o7", { "corner1" : vector(-30, -30.681, 89.5) * millimeter, "corner2" : vector(-26, -28.881, 101.5) * millimeter });
    fCuboid(context, C1 + "o8", { "corner1" : vector(-30, -53.119, 89.5) * millimeter, "corner2" : vector(-26, -51.319, 101.5) * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkQVLAmbossO_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV L: QV-Rahmen v2 Amboss oben (10 dick)", color(0.93, 0.55, 0.2));
}

function pk_pkQVLAmbossU(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkQVLAmbossU_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-95.5, -60, 23.5) * millimeter, "corner2" : vector(-24.5, -26, 33.5) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(-95.5, -33.181, 33.49) * millimeter, "corner2" : vector(-85.5, -31.181, 37.5) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(-95.5, -50.819, 33.49) * millimeter, "corner2" : vector(-85.5, -48.819, 37.5) * millimeter });
    fCuboid(context, A0 + "s3", { "corner1" : vector(-34.5, -33.181, 33.49) * millimeter, "corner2" : vector(-24.5, -31.181, 37.5) * millimeter });
    fCuboid(context, A0 + "s4", { "corner1" : vector(-34.5, -50.819, 33.49) * millimeter, "corner2" : vector(-24.5, -48.819, 37.5) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkQVLAmbossU_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkQVLAmbossU_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-86, -25, 28.5) * millimeter, "topCenter" : vector(-86, -38, 28.5) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(-60, -25, 28.5) * millimeter, "topCenter" : vector(-60, -38, 28.5) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(-34, -25, 28.5) * millimeter, "topCenter" : vector(-34, -38, 28.5) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(-86, -25, 28.5) * millimeter, "topCenter" : vector(-86, -61, 28.5) * millimeter, "radius" : 1.3 * millimeter });
    fCuboid(context, C1 + "o4", { "corner1" : vector(-94, -30.681, 22.5) * millimeter, "corner2" : vector(-90, -28.881, 34.5) * millimeter });
    fCuboid(context, C1 + "o5", { "corner1" : vector(-94, -53.119, 22.5) * millimeter, "corner2" : vector(-90, -51.319, 34.5) * millimeter });
    fCylinder(context, C1 + "o6", { "bottomCenter" : vector(-34, -25, 28.5) * millimeter, "topCenter" : vector(-34, -61, 28.5) * millimeter, "radius" : 1.3 * millimeter });
    fCuboid(context, C1 + "o7", { "corner1" : vector(-30, -30.681, 22.5) * millimeter, "corner2" : vector(-26, -28.881, 34.5) * millimeter });
    fCuboid(context, C1 + "o8", { "corner1" : vector(-30, -53.119, 22.5) * millimeter, "corner2" : vector(-26, -51.319, 34.5) * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkQVLAmbossU_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV L: QV-Rahmen v2 Amboss unten (gleiches Teil, 180° gedreht)", color(0.93, 0.55, 0.2));
}

function pk_pkQVLSteg(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkQVLSteg_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-95.5, -67.2, 20.35) * millimeter, "corner2" : vector(-24.5, -60, 103.65) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(-86, -60.01, 20.35) * millimeter, "corner2" : vector(-34, -55, 23.35) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(-86, -60.01, 100.65) * millimeter, "corner2" : vector(-34, -55, 103.65) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkQVLSteg_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkQVLSteg_c1";
    fCuboid(context, C1 + "o0", { "corner1" : vector(-84.5, -68.2, 34) * millimeter, "corner2" : vector(-35.5, -59, 90) * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkQVLSteg_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "pkQVLSteg_a2";
    fCuboid(context, A2 + "s0", { "corner1" : vector(-69, -67.2, 33.9) * millimeter, "corner2" : vector(-51, -60, 90.1) * millimeter });
    fCylinder(context, A2 + "s1", { "bottomCenter" : vector(-60, -57, 62) * millimeter, "topCenter" : vector(-60, -67.2, 62) * millimeter, "radius" : 18 * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "pkQVLSteg_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 3";
    const C3 = id + "pkQVLSteg_c3";
    fCylinder(context, C3 + "o0", { "bottomCenter" : vector(-60, -58.2, 62) * millimeter, "topCenter" : vector(-60, -68.2, 62) * millimeter, "radius" : 15.15 * millimeter });
    fCylinder(context, C3 + "o1", { "bottomCenter" : vector(-60, -56, 62) * millimeter, "topCenter" : vector(-60, -58.21, 62) * millimeter, "radius" : 12.25 * millimeter });
    coneOp(context, C3 + "o2", vector(-60, -66.6, 62) * millimeter, vector(-60, -67.21, 62) * millimeter, 15.15, 15.75);
    fCylinder(context, C3 + "o3", { "bottomCenter" : vector(-86, -59, 28.5) * millimeter, "topCenter" : vector(-86, -68.2, 28.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o4", { "bottomCenter" : vector(-86, -59, 95.5) * millimeter, "topCenter" : vector(-86, -68.2, 95.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o5", { "bottomCenter" : vector(-34, -59, 28.5) * millimeter, "topCenter" : vector(-34, -68.2, 28.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o6", { "bottomCenter" : vector(-34, -59, 95.5) * millimeter, "topCenter" : vector(-34, -68.2, 95.5) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 3";
    cutAll(context, id + "pkQVLSteg_x3", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), qCreatedBy(C3, EntityType.BODY));
    prog[] = "Körper Stufe 4";
    const A4 = id + "pkQVLSteg_a4";
    pgOp(context, A4 + "s0", vector(-60, -58.2, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[13.154, 7.017], [13.543, 7.242], [13.043, 8.108], [12.654, 7.883]], 8.2);
    pgOp(context, A4 + "s1", vector(-60, -58.2, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[0.5, 14.9], [0.5, 15.35], [-0.5, 15.35], [-0.5, 14.9]], 8.2);
    pgOp(context, A4 + "s2", vector(-60, -58.2, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-12.654, 7.883], [-13.043, 8.108], [-13.543, 7.242], [-13.154, 7.017]], 8.2);
    pgOp(context, A4 + "s3", vector(-60, -58.2, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-13.154, -7.017], [-13.543, -7.242], [-13.043, -8.108], [-12.654, -7.883]], 8.2);
    pgOp(context, A4 + "s4", vector(-60, -58.2, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-0.5, -14.9], [-0.5, -15.35], [0.5, -15.35], [0.5, -14.9]], 8.2);
    pgOp(context, A4 + "s5", vector(-60, -58.2, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[12.654, -7.883], [13.043, -8.108], [13.543, -7.242], [13.154, -7.017]], 8.2);
    prog[] = "Vereinigen Stufe 4";
    unionAll(context, id + "pkQVLSteg_u4", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]), "QV L: QV-Rahmen v2 Steg vorn mit Gegenlager 6200 (7,2 dick)", color(0.93, 0.55, 0.2));
}

function pk_pkQVLWelle(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkQVLWelle_a0";
    coneOp(context, A0 + "s0", vector(-60, 7.8, 62) * millimeter, vector(-60, 7.4, 62) * millimeter, 6.6, 7);
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-60, 7.41, 62) * millimeter, "topCenter" : vector(-60, -7.2, 62) * millimeter, "radius" : 7 * millimeter });
    coneOp(context, A0 + "s2", vector(-60, -7.1, 62) * millimeter, vector(-60, -11, 62) * millimeter, 7, 10.9);
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(-60, -10.99, 62) * millimeter, "topCenter" : vector(-60, -29, 62) * millimeter, "radius" : 10.9 * millimeter });
    coneOp(context, A0 + "s4", vector(-56.5, -27.6, 62) * millimeter, vector(-56.5, -29, 62) * millimeter, 7.05, 8.45);
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(-56.5, -28.99, 62) * millimeter, "topCenter" : vector(-56.5, -52.8, 62) * millimeter, "radius" : 8.45 * millimeter });
    pgOp(context, A0 + "s6", vector(-60, -52.79, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-4.794, -1.329], [-4.601, -1.892], [-4.343, -2.427], [-4.022, -2.928], [-3.644, -3.387], [-3.213, -3.798], [-2.737, -4.154], [-2.222, -4.451], [-1.675, -4.685], [-1.104, -4.851], [-0.517, -4.948], [0.077, -4.974], [0.671, -4.93], [1.254, -4.814], [1.82, -4.63], [2.359, -4.38], [2.865, -4.067], [3.33, -3.696], [3.748, -3.272], [4.111, -2.801], [4.416, -2.291], [4.658, -1.747], [4.833, -1.179], [4.939, -0.594], [4.975, 0], [4.939, 0.594], [4.833, 1.179], [4.658, 1.747], [4.416, 2.291], [4.111, 2.801], [3.748, 3.272], [3.33, 3.696], [2.865, 4.067], [2.359, 4.38], [1.82, 4.63], [1.254, 4.814], [0.671, 4.93], [0.077, 4.974], [-0.517, 4.948], [-1.104, 4.851], [-1.675, 4.685], [-2.222, 4.451], [-2.737, 4.154], [-3.213, 3.798], [-3.644, 3.387], [-4.022, 2.928], [-4.343, 2.427], [-4.601, 1.892], [-4.794, 1.329], [-4.811, 1.219], [-4.827, 1.109], [-4.84, 0.999], [-4.853, 0.888], [-4.864, 0.777], [-4.873, 0.667], [-4.882, 0.556], [-4.888, 0.445], [-4.893, 0.334], [-4.897, 0.222], [-4.899, 0.111], [-4.9, 0], [-4.899, -0.111], [-4.897, -0.222], [-4.893, -0.334], [-4.888, -0.445], [-4.882, -0.556], [-4.873, -0.667], [-4.864, -0.777], [-4.853, -0.888], [-4.84, -0.999], [-4.827, -1.109], [-4.811, -1.219]], 14.11);
    pgOp(context, A0 + "s7", vector(-60, -59, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[4.775, -0.45], [5.095, -0.45], [5.095, 0.45], [4.775, 0.45]], 7.1);
    pgOp(context, A0 + "s8", vector(-60, -59, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-0.801, 4.729], [-0.884, 5.038], [-1.753, 4.805], [-1.671, 4.496]], 7.1);
    pgOp(context, A0 + "s9", vector(-60, -59, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-1.671, -4.496], [-1.753, -4.805], [-0.884, -5.038], [-0.801, -4.729]], 7.1);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkQVLWelle_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkQVLWelle_c1";
    fCuboid(context, C1 + "o0", { "corner1" : vector(-51.5, -19.4, 48) * millimeter, "corner2" : vector(-46, -6.5, 76) * millimeter });
    fCuboid(context, C1 + "o1", { "corner1" : vector(-74, -19.4, 48) * millimeter, "corner2" : vector(-68.5, -6.5, 76) * millimeter });
    pgOp(context, C1 + "o2", vector(-60, -28.4, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[6.786, 10.498], [5.623, 11.164], [4.396, 11.701], [3.119, 12.105], [1.805, 12.369], [0.471, 12.491], [-0.869, 12.47], [-2.198, 12.305], [-3.503, 11.999], [-4.767, 11.555], [-5.976, 10.979], [-7.117, 10.276], [-8.176, 9.456], [-9.141, 8.526], [-10.001, 7.499], [-10.746, 6.386], [-11.368, 5.199], [-11.859, 3.952], [-12.214, 2.66], [-12.428, 1.338], [-12.5, 0], [-12.428, -1.338], [-12.214, -2.66], [-11.859, -3.952], [-11.368, -5.199], [-10.746, -6.386], [-10.001, -7.499], [-9.141, -8.526], [-8.176, -9.456], [-7.117, -10.276], [-5.976, -10.979], [-4.767, -11.555], [-3.503, -11.999], [-2.198, -12.305], [-0.869, -12.47], [0.471, -12.491], [1.805, -12.369], [3.119, -12.105], [4.396, -11.701], [5.623, -11.164], [6.786, -10.498], [5.789, -10.759], [4.772, -10.926], [3.744, -10.997], [2.714, -10.972], [1.691, -10.85], [0.684, -10.633], [-0.299, -10.323], [-1.248, -9.922], [-2.156, -9.435], [-3.014, -8.864], [-3.814, -8.216], [-4.551, -7.495], [-5.217, -6.709], [-5.807, -5.864], [-6.315, -4.967], [-6.736, -4.027], [-7.068, -3.052], [-7.307, -2.05], [-7.452, -1.029], [-7.5, 0], [-7.452, 1.029], [-7.307, 2.05], [-7.068, 3.052], [-6.736, 4.027], [-6.315, 4.967], [-5.807, 5.864], [-5.217, 6.709], [-4.551, 7.495], [-3.814, 8.216], [-3.014, 8.864], [-2.156, 9.435], [-1.248, 9.922], [-0.299, 10.323], [0.684, 10.633], [1.691, 10.85], [2.714, 10.972], [3.744, 10.997], [4.772, 10.926], [5.789, 10.759]], 0.61);
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(-60, -3, 65.8) * millimeter, "topCenter" : vector(-60, -3, 70) * millimeter, "radius" : 1.6 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(-60, -8, 62) * millimeter, "topCenter" : vector(-60, -53.01, 62) * millimeter, "radius" : 4.15 * millimeter });
    fCylinder(context, C1 + "o5", { "bottomCenter" : vector(-60, -53, 62) * millimeter, "topCenter" : vector(-60, -67.9, 62) * millimeter, "radius" : 4 * millimeter });
    fCylinder(context, C1 + "o6", { "bottomCenter" : vector(-60, 4.25, 62) * millimeter, "topCenter" : vector(-60, -8.01, 62) * millimeter, "radius" : 3.6 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkQVLWelle_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV L: QV-Getriebe Welle mit Zapfen fuer 6200 (ein Teil, Exzenter e 3,5, M8-Kern)", color(0.93, 0.55, 0.2));
}

function pk_pkQVLRing(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkQVLRing_a0";
    pgOp(context, A0 + "s0", vector(-60, -53, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-7.5, 0], [-7.494, -0.36], [-7.476, -0.719], [-7.447, -1.078], [-7.406, -1.436], [-7.353, -1.792], [-7.289, -2.146], [-7.213, -2.498], [-7.125, -2.847], [-7.026, -3.193], [-6.916, -3.536], [-6.795, -3.875], [-6.663, -4.21], [-6.519, -4.54], [-6.366, -4.865], [-6.201, -5.185], [-6.026, -5.5], [-5.841, -5.809], [-5.646, -6.111], [-5.441, -6.407], [-5.227, -6.696], [-5.003, -6.978], [-4.77, -7.253], [-4.529, -7.519], [-4.278, -7.778], [-4.019, -8.028], [-3.753, -8.27], [-3.478, -8.503], [-3.196, -8.727], [-2.907, -8.941], [-2.611, -9.146], [-2.309, -9.341], [-2, -9.526], [-1.685, -9.701], [-1.365, -9.866], [-1.04, -10.02], [-0.71, -10.163], [-0.375, -10.295], [-0.036, -10.416], [0.307, -10.526], [0.653, -10.625], [1.002, -10.713], [1.354, -10.789], [1.708, -10.853], [2.064, -10.906], [2.422, -10.947], [2.781, -10.976], [3.14, -10.994], [3.5, -11], [3.86, -10.994], [4.219, -10.976], [4.578, -10.947], [4.936, -10.906], [5.292, -10.853], [5.646, -10.789], [5.998, -10.713], [6.347, -10.625], [6.693, -10.526], [7.036, -10.416], [7.375, -10.295], [7.71, -10.163], [8.04, -10.02], [8.365, -9.866], [8.685, -9.701], [9, -9.526], [9.309, -9.341], [9.611, -9.146], [9.907, -8.941], [10.196, -8.727], [10.478, -8.503], [10.753, -8.27], [11.02, -8.028], [11.278, -7.778], [11.528, -7.519], [11.77, -7.253], [12.003, -6.978], [12.227, -6.696], [12.441, -6.407], [12.646, -6.111], [12.841, -5.809], [13.026, -5.5], [13.201, -5.185], [13.366, -4.865], [13.52, -4.54], [13.663, -4.21], [13.795, -3.875], [13.916, -3.536], [14.026, -3.193], [14.125, -2.847], [14.213, -2.498], [14.289, -2.146], [14.353, -1.792], [14.406, -1.436], [14.447, -1.078], [14.476, -0.719], [14.494, -0.36], [14.5, 0], [14.494, 0.36], [14.476, 0.719], [14.447, 1.078], [14.406, 1.436], [14.353, 1.792], [14.289, 2.146], [14.213, 2.498], [14.125, 2.847], [14.026, 3.193], [13.916, 3.536], [13.795, 3.875], [13.663, 4.21], [13.52, 4.54], [13.366, 4.865], [13.201, 5.185], [13.026, 5.5], [12.841, 5.809], [12.646, 6.111], [12.441, 6.407], [12.227, 6.696], [12.003, 6.978], [11.77, 7.253], [11.528, 7.519], [11.278, 7.778], [11.02, 8.028], [10.753, 8.27], [10.478, 8.503], [10.196, 8.727], [9.907, 8.941], [9.611, 9.146], [9.309, 9.341], [9, 9.526], [8.685, 9.701], [8.365, 9.866], [8.04, 10.02], [7.71, 10.163], [7.375, 10.295], [7.036, 10.416], [6.693, 10.526], [6.347, 10.625], [5.998, 10.713], [5.646, 10.789], [5.292, 10.853], [4.936, 10.906], [4.578, 10.947], [4.219, 10.976], [3.86, 10.994], [3.5, 11], [3.14, 10.994], [2.781, 10.976], [2.422, 10.947], [2.064, 10.906], [1.708, 10.853], [1.354, 10.789], [1.002, 10.713], [0.653, 10.625], [0.307, 10.526], [-0.036, 10.416], [-0.375, 10.295], [-0.71, 10.163], [-1.04, 10.02], [-1.365, 9.866], [-1.685, 9.701], [-2, 9.526], [-2.309, 9.341], [-2.611, 9.146], [-2.907, 8.941], [-3.196, 8.727], [-3.478, 8.503], [-3.753, 8.27], [-4.019, 8.028], [-4.278, 7.778], [-4.529, 7.519], [-4.77, 7.253], [-5.003, 6.978], [-5.227, 6.696], [-5.441, 6.407], [-5.646, 6.111], [-5.841, 5.809], [-6.026, 5.5], [-6.201, 5.185], [-6.366, 4.865], [-6.519, 4.54], [-6.663, 4.21], [-6.795, 3.875], [-6.916, 3.536], [-7.026, 3.193], [-7.125, 2.847], [-7.213, 2.498], [-7.289, 2.146], [-7.353, 1.792], [-7.406, 1.436], [-7.447, 1.078], [-7.476, 0.719], [-7.494, 0.36]], 3.3);
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-60, -56.29, 62) * millimeter, "topCenter" : vector(-60, -58, 62) * millimeter, "radius" : 6.75 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkQVLRing_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkQVLRing_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-60, -52, 62) * millimeter, "topCenter" : vector(-60, -59, 62) * millimeter, "radius" : 5.3 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkQVLRing_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV L: QV Distanzring zwischen 6203 und 6200 (lose, e 3,5)", color(0.93, 0.55, 0.2));
}

function pk_pkQVLHuelse(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkQVLHuelse_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-56.5, -29, 62) * millimeter, "topCenter" : vector(-56.5, -54, 62) * millimeter, "radius" : 22.7 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkQVLHuelse_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkQVLHuelse_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-56.5, -28, 62) * millimeter, "topCenter" : vector(-56.5, -53, 62) * millimeter, "radius" : 20.2 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(-56.5, -52, 62) * millimeter, "topCenter" : vector(-56.5, -55, 62) * millimeter, "radius" : 17.5 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkQVLHuelse_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV L: QV Lagerhuelse weit (Wand 2,5, ueber beide 6203)", color(0.93, 0.55, 0.2));
}

function pk_pkQVLHohlrad(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkQVLHohlrad_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-60, -8.4, 62) * millimeter, "topCenter" : vector(-60, -19.4, 62) * millimeter, "radius" : 36.5 * millimeter });
    coneOp(context, A0 + "s1", vector(-60, -8.4, 62) * millimeter, vector(-60, -9.5, 62) * millimeter, 37.6, 36.5);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkQVLHohlrad_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkQVLHohlrad_c1";
    pgOp(context, C1 + "o0", vector(-60, -8.3, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-1.056, -31.832], [-0.947, -32.216], [-0.823, -32.6], [-0.682, -32.983], [-0.528, -33.366], [-0.36, -33.748], [0, -33.75], [0.36, -33.748], [0.528, -33.366], [0.682, -32.983], [0.823, -32.6], [0.947, -32.216], [1.056, -31.832], [1.539, -31.813], [2.021, -31.786], [2.166, -32.157], [2.328, -32.527], [2.504, -32.895], [2.695, -33.261], [2.899, -33.625], [3.257, -33.592], [3.616, -33.556], [3.746, -33.159], [3.863, -32.763], [3.965, -32.368], [4.052, -31.974], [4.123, -31.582], [4.602, -31.516], [5.08, -31.442], [5.26, -31.798], [5.456, -32.15], [5.667, -32.5], [5.892, -32.846], [6.13, -33.188], [6.484, -33.121], [6.837, -33.05], [6.929, -32.643], [7.007, -32.237], [7.071, -31.834], [7.119, -31.434], [7.152, -31.037], [7.622, -30.924], [8.091, -30.805], [8.304, -31.142], [8.534, -31.474], [8.777, -31.801], [9.035, -32.124], [9.305, -32.442], [9.651, -32.341], [9.995, -32.236], [10.047, -31.822], [10.085, -31.411], [10.11, -31.003], [10.12, -30.6], [10.114, -30.201], [10.571, -30.044], [11.026, -29.881], [11.271, -30.195], [11.531, -30.503], [11.806, -30.805], [12.093, -31.102], [12.393, -31.392], [12.727, -31.258], [13.06, -31.121], [13.071, -30.703], [13.07, -30.291], [13.055, -29.883], [13.026, -29.48], [12.982, -29.084], [13.422, -28.884], [13.858, -28.677], [14.133, -28.966], [14.421, -29.248], [14.724, -29.522], [15.038, -29.789], [15.365, -30.05], [15.684, -29.884], [16.002, -29.715], [15.973, -29.299], [15.932, -28.888], [15.878, -28.483], [15.81, -28.086], [15.728, -27.696], [16.147, -27.454], [16.561, -27.206], [16.862, -27.467], [17.177, -27.719], [17.504, -27.963], [17.843, -28.199], [18.193, -28.427], [18.495, -28.231], [18.796, -28.032], [18.727, -27.62], [18.646, -27.215], [18.553, -26.818], [18.447, -26.429], [18.328, -26.048], [18.721, -25.767], [19.11, -25.48], [19.434, -25.711], [19.772, -25.932], [20.121, -26.143], [20.481, -26.345], [20.852, -26.538], [21.134, -26.314], [21.413, -26.087], [21.305, -25.684], [21.186, -25.289], [21.055, -24.902], [20.912, -24.525], [20.756, -24.158], [21.12, -23.84], [21.48, -23.517], [21.825, -23.716], [22.183, -23.903], [22.551, -24.079], [22.928, -24.245], [23.316, -24.402], [23.575, -24.151], [23.831, -23.899], [23.684, -23.508], [23.527, -23.126], [23.36, -22.754], [23.181, -22.392], [22.991, -22.042], [23.323, -21.69], [23.649, -21.334], [24.012, -21.498], [24.386, -21.65], [24.769, -21.79], [25.162, -21.919], [25.562, -22.037], [25.796, -21.763], [26.026, -21.487], [25.843, -21.112], [25.649, -20.747], [25.447, -20.393], [25.234, -20.05], [25.011, -19.72], [25.307, -19.338], [25.598, -18.952], [25.975, -19.081], [26.362, -19.196], [26.757, -19.298], [27.16, -19.389], [27.57, -19.467], [27.776, -19.172], [27.979, -18.875], [27.759, -18.519], [27.532, -18.175], [27.296, -17.842], [27.052, -17.521], [26.797, -17.214], [27.056, -16.805], [27.307, -16.393], [27.695, -16.485], [28.091, -16.562], [28.494, -16.626], [28.904, -16.677], [29.32, -16.716], [29.496, -16.402], [29.67, -16.086], [29.417, -15.754], [29.158, -15.433], [28.891, -15.124], [28.616, -14.829], [28.334, -14.547], [28.551, -14.116], [28.762, -13.681], [29.157, -13.735], [29.559, -13.773], [29.966, -13.798], [30.379, -13.809], [30.796, -13.808], [30.942, -13.479], [31.084, -13.148], [30.8, -12.841], [30.511, -12.546], [30.216, -12.265], [29.914, -11.997], [29.605, -11.745], [29.78, -11.294], [29.948, -10.841], [30.346, -10.856], [30.75, -10.856], [31.158, -10.841], [31.57, -10.813], [31.985, -10.771], [32.098, -10.429], [32.208, -10.086], [31.896, -9.808], [31.579, -9.543], [31.258, -9.292], [30.932, -9.054], [30.601, -8.832], [30.731, -8.367], [30.855, -7.9], [31.253, -7.877], [31.654, -7.838], [32.059, -7.784], [32.466, -7.715], [32.875, -7.634], [32.955, -7.283], [33.031, -6.931], [32.694, -6.684], [32.353, -6.451], [32.009, -6.231], [31.662, -6.027], [31.31, -5.838], [31.395, -5.362], [31.473, -4.885], [31.867, -4.824], [32.263, -4.746], [32.66, -4.653], [33.059, -4.546], [33.459, -4.425], [33.504, -4.068], [33.545, -3.71], [33.186, -3.498], [32.825, -3.298], [32.461, -3.113], [32.095, -2.943], [31.728, -2.789], [31.766, -2.307], [31.798, -1.825], [32.184, -1.726], [32.57, -1.61], [32.957, -1.479], [33.343, -1.334], [33.73, -1.175], [33.74, -0.816], [33.747, -0.456], [33.369, -0.278], [32.99, -0.115], [32.61, 0.035], [32.23, 0.169], [31.849, 0.286], [31.841, 0.77], [31.825, 1.253], [32.2, 1.389], [32.574, 1.541], [32.946, 1.708], [33.316, 1.89], [33.685, 2.085], [33.661, 2.445], [33.633, 2.804], [33.24, 2.944], [32.847, 3.07], [32.454, 3.182], [32.063, 3.279], [31.672, 3.359], [31.618, 3.839], [31.556, 4.318], [31.916, 4.49], [32.273, 4.678], [32.627, 4.88], [32.978, 5.097], [33.327, 5.327], [33.268, 5.682], [33.206, 6.037], [32.801, 6.138], [32.397, 6.226], [31.996, 6.299], [31.597, 6.358], [31.2, 6.4], [31.1, 6.873], [30.992, 7.344], [31.333, 7.549], [31.671, 7.771], [32.004, 8.006], [32.333, 8.256], [32.657, 8.518], [32.565, 8.866], [32.468, 9.213], [32.055, 9.275], [31.645, 9.323], [31.238, 9.358], [30.836, 9.377], [30.437, 9.382], [30.291, 9.842], [30.138, 10.301], [30.459, 10.538], [30.773, 10.791], [31.082, 11.058], [31.385, 11.338], [31.683, 11.631], [31.557, 11.968], [31.427, 12.304], [31.01, 12.325], [30.598, 12.334], [30.189, 12.329], [29.787, 12.31], [29.39, 12.275], [29.2, 12.72], [29.003, 13.161], [29.299, 13.429], [29.588, 13.71], [29.869, 14.006], [30.144, 14.314], [30.412, 14.634], [30.254, 14.958], [30.093, 15.28], [29.676, 15.261], [29.264, 15.23], [28.859, 15.185], [28.459, 15.127], [28.067, 15.055], [27.836, 15.479], [27.598, 15.899], [27.866, 16.194], [28.126, 16.502], [28.378, 16.823], [28.622, 17.157], [28.858, 17.501], [28.669, 17.808], [28.478, 18.113], [28.064, 18.054], [27.658, 17.983], [27.258, 17.9], [26.867, 17.803], [26.483, 17.693], [26.212, 18.093], [25.934, 18.488], [26.173, 18.808], [26.402, 19.14], [26.622, 19.484], [26.832, 19.839], [27.034, 20.204], [26.817, 20.492], [26.597, 20.777], [26.191, 20.678], [25.793, 20.568], [25.404, 20.447], [25.023, 20.313], [24.652, 20.166], [24.343, 20.538], [24.029, 20.905], [24.236, 21.246], [24.432, 21.599], [24.617, 21.962], [24.792, 22.336], [24.958, 22.719], [24.714, 22.984], [24.467, 23.247], [24.073, 23.109], [23.688, 22.962], [23.311, 22.803], [22.946, 22.633], [22.591, 22.452], [22.248, 22.792], [21.899, 23.127], [22.072, 23.486], [22.233, 23.856], [22.383, 24.235], [22.521, 24.625], [22.649, 25.022], [22.38, 25.262], [22.11, 25.5], [21.73, 25.325], [21.361, 25.141], [21.002, 24.947], [20.654, 24.742], [20.319, 24.527], [19.944, 24.833], [19.565, 25.132], [19.703, 25.506], [19.827, 25.89], [19.939, 26.283], [20.039, 26.683], [20.128, 27.091], [19.838, 27.304], [19.545, 27.514], [19.185, 27.304], [18.835, 27.085], [18.496, 26.857], [18.17, 26.62], [17.856, 26.374], [17.454, 26.642], [17.048, 26.903], [17.149, 27.289], [17.236, 27.683], [17.309, 28.084], [17.37, 28.493], [17.419, 28.907], [17.11, 29.091], [16.799, 29.272], [16.46, 29.028], [16.133, 28.776], [15.818, 28.517], [15.516, 28.25], [15.228, 27.974], [14.801, 28.202], [14.372, 28.423], [14.435, 28.817], [14.483, 29.217], [14.518, 29.624], [14.539, 30.036], [14.548, 30.453], [14.222, 30.607], [13.895, 30.757], [13.582, 30.481], [13.28, 30.199], [12.992, 29.91], [12.717, 29.615], [12.457, 29.313], [12.011, 29.499], [11.562, 29.677], [11.586, 30.075], [11.596, 30.479], [11.591, 30.887], [11.573, 31.299], [11.541, 31.715], [11.202, 31.837], [10.862, 31.954], [10.576, 31.65], [10.303, 31.34], [10.044, 31.025], [9.799, 30.704], [9.569, 30.378], [9.107, 30.52], [8.643, 30.655], [8.63, 31.053], [8.6, 31.456], [8.556, 31.861], [8.498, 32.27], [8.426, 32.681], [8.077, 32.769], [7.727, 32.854], [7.472, 32.523], [7.231, 32.188], [7.003, 31.849], [6.79, 31.507], [6.593, 31.16], [6.119, 31.257], [5.644, 31.346], [5.592, 31.741], [5.524, 32.139], [5.441, 32.538], [5.344, 32.939], [5.232, 33.342], [4.877, 33.396], [4.52, 33.446], [4.298, 33.092], [4.09, 32.735], [3.896, 32.376], [3.717, 32.015], [3.555, 31.651], [3.074, 31.701], [2.593, 31.744], [2.503, 32.133], [2.397, 32.522], [2.275, 32.911], [2.139, 33.301], [1.99, 33.691], [1.631, 33.711], [1.271, 33.726], [1.085, 33.352], [0.912, 32.977], [0.753, 32.601], [0.61, 32.224], [0.483, 31.846], [0, 31.85], [-0.483, 31.846], [-0.61, 32.224], [-0.753, 32.601], [-0.912, 32.977], [-1.085, 33.352], [-1.271, 33.726], [-1.631, 33.711], [-1.99, 33.691], [-2.139, 33.301], [-2.275, 32.911], [-2.397, 32.522], [-2.503, 32.133], [-2.593, 31.744], [-3.074, 31.701], [-3.555, 31.651], [-3.717, 32.015], [-3.896, 32.376], [-4.09, 32.735], [-4.298, 33.092], [-4.52, 33.446], [-4.877, 33.396], [-5.232, 33.342], [-5.344, 32.939], [-5.441, 32.538], [-5.524, 32.139], [-5.592, 31.741], [-5.644, 31.346], [-6.119, 31.257], [-6.593, 31.16], [-6.79, 31.507], [-7.003, 31.849], [-7.231, 32.188], [-7.472, 32.523], [-7.727, 32.854], [-8.077, 32.769], [-8.426, 32.681], [-8.498, 32.27], [-8.556, 31.861], [-8.6, 31.456], [-8.63, 31.053], [-8.643, 30.655], [-9.107, 30.52], [-9.569, 30.378], [-9.799, 30.704], [-10.044, 31.025], [-10.303, 31.34], [-10.576, 31.65], [-10.862, 31.954], [-11.202, 31.837], [-11.541, 31.715], [-11.573, 31.299], [-11.591, 30.887], [-11.596, 30.479], [-11.586, 30.075], [-11.562, 29.677], [-12.011, 29.499], [-12.457, 29.313], [-12.717, 29.615], [-12.992, 29.91], [-13.28, 30.199], [-13.582, 30.481], [-13.895, 30.757], [-14.222, 30.607], [-14.548, 30.453], [-14.539, 30.036], [-14.518, 29.624], [-14.483, 29.217], [-14.435, 28.817], [-14.372, 28.423], [-14.801, 28.202], [-15.228, 27.974], [-15.516, 28.25], [-15.818, 28.517], [-16.133, 28.776], [-16.46, 29.028], [-16.799, 29.272], [-17.11, 29.091], [-17.419, 28.907], [-17.37, 28.493], [-17.309, 28.084], [-17.236, 27.683], [-17.149, 27.289], [-17.048, 26.903], [-17.454, 26.642], [-17.856, 26.374], [-18.17, 26.62], [-18.496, 26.857], [-18.835, 27.085], [-19.185, 27.304], [-19.545, 27.514], [-19.838, 27.304], [-20.128, 27.091], [-20.039, 26.683], [-19.939, 26.283], [-19.827, 25.89], [-19.703, 25.506], [-19.565, 25.132], [-19.944, 24.833], [-20.319, 24.527], [-20.654, 24.742], [-21.002, 24.947], [-21.361, 25.141], [-21.73, 25.325], [-22.11, 25.5], [-22.38, 25.262], [-22.649, 25.022], [-22.521, 24.625], [-22.383, 24.235], [-22.233, 23.856], [-22.072, 23.486], [-21.899, 23.127], [-22.248, 22.792], [-22.591, 22.452], [-22.946, 22.633], [-23.311, 22.803], [-23.688, 22.962], [-24.073, 23.109], [-24.467, 23.247], [-24.714, 22.984], [-24.958, 22.719], [-24.792, 22.336], [-24.617, 21.962], [-24.432, 21.599], [-24.236, 21.246], [-24.029, 20.905], [-24.343, 20.538], [-24.652, 20.166], [-25.023, 20.313], [-25.404, 20.447], [-25.793, 20.568], [-26.191, 20.678], [-26.597, 20.777], [-26.817, 20.492], [-27.034, 20.204], [-26.832, 19.839], [-26.622, 19.484], [-26.402, 19.14], [-26.173, 18.808], [-25.934, 18.488], [-26.212, 18.093], [-26.483, 17.693], [-26.867, 17.803], [-27.258, 17.9], [-27.658, 17.983], [-28.064, 18.054], [-28.478, 18.113], [-28.669, 17.808], [-28.858, 17.501], [-28.622, 17.157], [-28.378, 16.823], [-28.126, 16.502], [-27.866, 16.194], [-27.598, 15.899], [-27.836, 15.479], [-28.067, 15.055], [-28.459, 15.127], [-28.859, 15.185], [-29.264, 15.23], [-29.676, 15.261], [-30.093, 15.28], [-30.254, 14.958], [-30.412, 14.634], [-30.144, 14.314], [-29.869, 14.006], [-29.588, 13.71], [-29.299, 13.429], [-29.003, 13.161], [-29.2, 12.72], [-29.39, 12.275], [-29.787, 12.31], [-30.189, 12.329], [-30.598, 12.334], [-31.01, 12.325], [-31.427, 12.304], [-31.557, 11.968], [-31.683, 11.631], [-31.385, 11.338], [-31.082, 11.058], [-30.773, 10.791], [-30.459, 10.538], [-30.138, 10.301], [-30.291, 9.842], [-30.437, 9.382], [-30.836, 9.377], [-31.238, 9.358], [-31.645, 9.323], [-32.055, 9.275], [-32.468, 9.213], [-32.565, 8.866], [-32.657, 8.518], [-32.333, 8.256], [-32.004, 8.006], [-31.671, 7.771], [-31.333, 7.549], [-30.992, 7.344], [-31.1, 6.873], [-31.2, 6.4], [-31.597, 6.358], [-31.996, 6.299], [-32.397, 6.226], [-32.801, 6.138], [-33.206, 6.037], [-33.268, 5.682], [-33.327, 5.327], [-32.978, 5.097], [-32.627, 4.88], [-32.273, 4.678], [-31.916, 4.49], [-31.556, 4.318], [-31.618, 3.839], [-31.672, 3.359], [-32.063, 3.279], [-32.454, 3.182], [-32.847, 3.07], [-33.24, 2.944], [-33.633, 2.804], [-33.661, 2.445], [-33.685, 2.085], [-33.316, 1.89], [-32.946, 1.708], [-32.574, 1.541], [-32.2, 1.389], [-31.825, 1.253], [-31.841, 0.77], [-31.849, 0.286], [-32.23, 0.169], [-32.61, 0.035], [-32.99, -0.115], [-33.369, -0.278], [-33.747, -0.456], [-33.74, -0.816], [-33.73, -1.175], [-33.343, -1.334], [-32.957, -1.479], [-32.57, -1.61], [-32.184, -1.726], [-31.798, -1.825], [-31.766, -2.307], [-31.728, -2.789], [-32.095, -2.943], [-32.461, -3.113], [-32.825, -3.298], [-33.186, -3.498], [-33.545, -3.71], [-33.504, -4.068], [-33.459, -4.425], [-33.059, -4.546], [-32.66, -4.653], [-32.263, -4.746], [-31.867, -4.824], [-31.473, -4.885], [-31.395, -5.362], [-31.31, -5.838], [-31.662, -6.027], [-32.009, -6.231], [-32.353, -6.451], [-32.694, -6.684], [-33.031, -6.931], [-32.955, -7.283], [-32.875, -7.634], [-32.466, -7.715], [-32.059, -7.784], [-31.654, -7.838], [-31.253, -7.877], [-30.855, -7.9], [-30.731, -8.367], [-30.601, -8.832], [-30.932, -9.054], [-31.258, -9.292], [-31.579, -9.543], [-31.896, -9.808], [-32.208, -10.086], [-32.098, -10.429], [-31.985, -10.771], [-31.57, -10.813], [-31.158, -10.841], [-30.75, -10.856], [-30.346, -10.856], [-29.948, -10.841], [-29.78, -11.294], [-29.605, -11.745], [-29.914, -11.997], [-30.216, -12.265], [-30.511, -12.546], [-30.8, -12.841], [-31.084, -13.148], [-30.942, -13.479], [-30.796, -13.808], [-30.379, -13.809], [-29.966, -13.798], [-29.559, -13.773], [-29.157, -13.735], [-28.762, -13.681], [-28.551, -14.116], [-28.334, -14.547], [-28.616, -14.829], [-28.891, -15.124], [-29.158, -15.433], [-29.417, -15.754], [-29.67, -16.086], [-29.496, -16.402], [-29.32, -16.716], [-28.904, -16.677], [-28.494, -16.626], [-28.091, -16.562], [-27.695, -16.485], [-27.307, -16.393], [-27.056, -16.805], [-26.797, -17.214], [-27.052, -17.521], [-27.296, -17.842], [-27.532, -18.175], [-27.759, -18.519], [-27.979, -18.875], [-27.776, -19.172], [-27.57, -19.467], [-27.16, -19.389], [-26.757, -19.298], [-26.362, -19.196], [-25.975, -19.081], [-25.598, -18.952], [-25.307, -19.338], [-25.011, -19.72], [-25.234, -20.05], [-25.447, -20.393], [-25.649, -20.747], [-25.843, -21.112], [-26.026, -21.487], [-25.796, -21.763], [-25.562, -22.037], [-25.162, -21.919], [-24.769, -21.79], [-24.386, -21.65], [-24.012, -21.498], [-23.649, -21.334], [-23.323, -21.69], [-22.991, -22.042], [-23.181, -22.392], [-23.36, -22.754], [-23.527, -23.126], [-23.684, -23.508], [-23.831, -23.899], [-23.575, -24.151], [-23.316, -24.402], [-22.928, -24.245], [-22.551, -24.079], [-22.183, -23.903], [-21.825, -23.716], [-21.48, -23.517], [-21.12, -23.84], [-20.756, -24.158], [-20.912, -24.525], [-21.055, -24.902], [-21.186, -25.289], [-21.305, -25.684], [-21.413, -26.087], [-21.134, -26.314], [-20.852, -26.538], [-20.481, -26.345], [-20.121, -26.143], [-19.772, -25.932], [-19.434, -25.711], [-19.11, -25.48], [-18.721, -25.767], [-18.328, -26.048], [-18.447, -26.429], [-18.553, -26.818], [-18.646, -27.215], [-18.727, -27.62], [-18.796, -28.032], [-18.495, -28.231], [-18.193, -28.427], [-17.843, -28.199], [-17.504, -27.963], [-17.177, -27.719], [-16.862, -27.467], [-16.561, -27.206], [-16.147, -27.454], [-15.728, -27.696], [-15.81, -28.086], [-15.878, -28.483], [-15.932, -28.888], [-15.973, -29.299], [-16.002, -29.715], [-15.684, -29.884], [-15.365, -30.05], [-15.038, -29.789], [-14.724, -29.522], [-14.421, -29.248], [-14.133, -28.966], [-13.858, -28.677], [-13.422, -28.884], [-12.982, -29.084], [-13.026, -29.48], [-13.055, -29.883], [-13.07, -30.291], [-13.071, -30.703], [-13.06, -31.121], [-12.727, -31.258], [-12.393, -31.392], [-12.093, -31.102], [-11.806, -30.805], [-11.531, -30.503], [-11.271, -30.195], [-11.026, -29.881], [-10.571, -30.044], [-10.114, -30.201], [-10.12, -30.6], [-10.11, -31.003], [-10.085, -31.411], [-10.047, -31.822], [-9.995, -32.236], [-9.651, -32.341], [-9.305, -32.442], [-9.035, -32.124], [-8.777, -31.801], [-8.534, -31.474], [-8.304, -31.142], [-8.091, -30.805], [-7.622, -30.924], [-7.152, -31.037], [-7.119, -31.434], [-7.071, -31.834], [-7.007, -32.237], [-6.929, -32.643], [-6.837, -33.05], [-6.484, -33.121], [-6.13, -33.188], [-5.892, -32.846], [-5.667, -32.5], [-5.456, -32.15], [-5.26, -31.798], [-5.08, -31.442], [-4.602, -31.516], [-4.123, -31.582], [-4.052, -31.974], [-3.965, -32.368], [-3.863, -32.763], [-3.746, -33.159], [-3.616, -33.556], [-3.257, -33.592], [-2.899, -33.625], [-2.695, -33.261], [-2.504, -32.895], [-2.328, -32.527], [-2.166, -32.157], [-2.021, -31.786], [-1.539, -31.813]], 8.1);
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkQVLHohlrad_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "pkQVLHohlrad_a2";
    fCylinder(context, A2 + "s0", { "bottomCenter" : vector(-60, 1.5, 62) * millimeter, "topCenter" : vector(-60, -8.41, 62) * millimeter, "radius" : 37.6 * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "pkQVLHohlrad_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 3";
    const C3 = id + "pkQVLHohlrad_c3";
    fCylinder(context, C3 + "o0", { "bottomCenter" : vector(-60, 2.5, 62) * millimeter, "topCenter" : vector(-60, -8.42, 62) * millimeter, "radius" : 34.4 * millimeter });
    prog[] = "Abziehen Stufe 3";
    cutAll(context, id + "pkQVLHohlrad_x3", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), qCreatedBy(C3, EntityType.BODY));
    prog[] = "Körper Stufe 4";
    const A4 = id + "pkQVLHohlrad_a4";
    fCylinder(context, A4 + "s0", { "bottomCenter" : vector(-60, -8.39, 62) * millimeter, "topCenter" : vector(-60, -16.5, 62) * millimeter, "radius" : 15 * millimeter });
    fCylinder(context, A4 + "s1", { "bottomCenter" : vector(-60, 0.4, 62) * millimeter, "topCenter" : vector(-60, -8.4, 62) * millimeter, "radius" : 12 * millimeter });
    prog[] = "Vereinigen Stufe 4";
    unionAll(context, id + "pkQVLHohlrad_u4", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 5";
    const C5 = id + "pkQVLHohlrad_c5";
    pgOp(context, C5 + "o0", vector(-60, -10.8, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[8.75, 6.911], [8.206, 7.549], [7.616, 8.144], [6.983, 8.693], [6.31, 9.193], [5.601, 9.641], [4.861, 10.034], [4.094, 10.371], [3.303, 10.649], [2.494, 10.867], [1.671, 11.024], [0.838, 11.118], [0, 11.15], [-0.838, 11.118], [-1.671, 11.024], [-2.494, 10.867], [-3.303, 10.649], [-4.094, 10.371], [-4.861, 10.034], [-5.601, 9.641], [-6.31, 9.193], [-6.983, 8.693], [-7.616, 8.144], [-8.206, 7.549], [-8.75, 6.911], [-8.75, -6.911], [-8.206, -7.549], [-7.616, -8.144], [-6.983, -8.693], [-6.31, -9.193], [-5.601, -9.641], [-4.861, -10.034], [-4.094, -10.371], [-3.303, -10.649], [-2.494, -10.867], [-1.671, -11.024], [-0.838, -11.118], [0, -11.15], [0.838, -11.118], [1.671, -11.024], [2.494, -10.867], [3.303, -10.649], [4.094, -10.371], [4.861, -10.034], [5.601, -9.641], [6.31, -9.193], [6.983, -8.693], [7.616, -8.144], [8.206, -7.549], [8.75, -6.911]], 8.7);
    coneOp(context, C5 + "o1", vector(-60, -6.5, 62) * millimeter, vector(-60, -10.81, 62) * millimeter, 7.15, 11.45);
    fCylinder(context, C5 + "o2", { "bottomCenter" : vector(-60, 1.4, 62) * millimeter, "topCenter" : vector(-60, -7.5, 62) * millimeter, "radius" : 7.25 * millimeter });
    coneOp(context, C5 + "o3", vector(-60, -18.7, 62) * millimeter, vector(-60, -19.41, 62) * millimeter, 10.95, 11.66);
    fCylinder(context, C5 + "o4", { "bottomCenter" : vector(-60, -3, 68.5) * millimeter, "topCenter" : vector(-60, -3, 75) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C5 + "o5", { "bottomCenter" : vector(-29.988, -0.7, 67.937) * millimeter, "topCenter" : vector(-20.749, -0.7, 71.764) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o6", { "bottomCenter" : vector(-29.988, 1.3, 67.937) * millimeter, "topCenter" : vector(-20.749, 1.3, 71.764) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o7", { "bottomCenter" : vector(-29.988, 3.3, 67.937) * millimeter, "topCenter" : vector(-20.749, 3.3, 71.764) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o8", { "bottomCenter" : vector(-34.58, -0.7, 79.024) * millimeter, "topCenter" : vector(-25.341, -0.7, 82.851) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o9", { "bottomCenter" : vector(-34.58, 1.3, 79.024) * millimeter, "topCenter" : vector(-25.341, 1.3, 82.851) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o10", { "bottomCenter" : vector(-34.58, 3.3, 79.024) * millimeter, "topCenter" : vector(-25.341, 3.3, 82.851) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o11", { "bottomCenter" : vector(-42.976, -0.7, 87.42) * millimeter, "topCenter" : vector(-39.149, -0.7, 96.659) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o12", { "bottomCenter" : vector(-42.976, 1.3, 87.42) * millimeter, "topCenter" : vector(-39.149, 1.3, 96.659) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o13", { "bottomCenter" : vector(-42.976, 3.3, 87.42) * millimeter, "topCenter" : vector(-39.149, 3.3, 96.659) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o14", { "bottomCenter" : vector(-54.063, -0.7, 92.012) * millimeter, "topCenter" : vector(-50.236, -0.7, 101.251) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o15", { "bottomCenter" : vector(-54.063, 1.3, 92.012) * millimeter, "topCenter" : vector(-50.236, 1.3, 101.251) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o16", { "bottomCenter" : vector(-54.063, 3.3, 92.012) * millimeter, "topCenter" : vector(-50.236, 3.3, 101.251) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o17", { "bottomCenter" : vector(-65.937, -0.7, 92.012) * millimeter, "topCenter" : vector(-69.764, -0.7, 101.251) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o18", { "bottomCenter" : vector(-65.937, 1.3, 92.012) * millimeter, "topCenter" : vector(-69.764, 1.3, 101.251) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o19", { "bottomCenter" : vector(-65.937, 3.3, 92.012) * millimeter, "topCenter" : vector(-69.764, 3.3, 101.251) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o20", { "bottomCenter" : vector(-77.024, -0.7, 87.42) * millimeter, "topCenter" : vector(-80.851, -0.7, 96.659) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o21", { "bottomCenter" : vector(-77.024, 1.3, 87.42) * millimeter, "topCenter" : vector(-80.851, 1.3, 96.659) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o22", { "bottomCenter" : vector(-77.024, 3.3, 87.42) * millimeter, "topCenter" : vector(-80.851, 3.3, 96.659) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o23", { "bottomCenter" : vector(-85.42, -0.7, 79.024) * millimeter, "topCenter" : vector(-94.659, -0.7, 82.851) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o24", { "bottomCenter" : vector(-85.42, 1.3, 79.024) * millimeter, "topCenter" : vector(-94.659, 1.3, 82.851) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o25", { "bottomCenter" : vector(-85.42, 3.3, 79.024) * millimeter, "topCenter" : vector(-94.659, 3.3, 82.851) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o26", { "bottomCenter" : vector(-90.012, -0.7, 67.937) * millimeter, "topCenter" : vector(-99.251, -0.7, 71.764) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o27", { "bottomCenter" : vector(-90.012, 1.3, 67.937) * millimeter, "topCenter" : vector(-99.251, 1.3, 71.764) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o28", { "bottomCenter" : vector(-90.012, 3.3, 67.937) * millimeter, "topCenter" : vector(-99.251, 3.3, 71.764) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o29", { "bottomCenter" : vector(-90.012, -0.7, 56.063) * millimeter, "topCenter" : vector(-99.251, -0.7, 52.236) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o30", { "bottomCenter" : vector(-90.012, 1.3, 56.063) * millimeter, "topCenter" : vector(-99.251, 1.3, 52.236) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o31", { "bottomCenter" : vector(-90.012, 3.3, 56.063) * millimeter, "topCenter" : vector(-99.251, 3.3, 52.236) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o32", { "bottomCenter" : vector(-85.42, -0.7, 44.976) * millimeter, "topCenter" : vector(-94.659, -0.7, 41.149) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o33", { "bottomCenter" : vector(-85.42, 1.3, 44.976) * millimeter, "topCenter" : vector(-94.659, 1.3, 41.149) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o34", { "bottomCenter" : vector(-85.42, 3.3, 44.976) * millimeter, "topCenter" : vector(-94.659, 3.3, 41.149) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o35", { "bottomCenter" : vector(-77.024, -0.7, 36.58) * millimeter, "topCenter" : vector(-80.851, -0.7, 27.341) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o36", { "bottomCenter" : vector(-77.024, 1.3, 36.58) * millimeter, "topCenter" : vector(-80.851, 1.3, 27.341) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o37", { "bottomCenter" : vector(-77.024, 3.3, 36.58) * millimeter, "topCenter" : vector(-80.851, 3.3, 27.341) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o38", { "bottomCenter" : vector(-65.937, -0.7, 31.988) * millimeter, "topCenter" : vector(-69.764, -0.7, 22.749) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o39", { "bottomCenter" : vector(-65.937, 1.3, 31.988) * millimeter, "topCenter" : vector(-69.764, 1.3, 22.749) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o40", { "bottomCenter" : vector(-65.937, 3.3, 31.988) * millimeter, "topCenter" : vector(-69.764, 3.3, 22.749) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o41", { "bottomCenter" : vector(-54.063, -0.7, 31.988) * millimeter, "topCenter" : vector(-50.236, -0.7, 22.749) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o42", { "bottomCenter" : vector(-54.063, 1.3, 31.988) * millimeter, "topCenter" : vector(-50.236, 1.3, 22.749) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o43", { "bottomCenter" : vector(-54.063, 3.3, 31.988) * millimeter, "topCenter" : vector(-50.236, 3.3, 22.749) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o44", { "bottomCenter" : vector(-42.976, -0.7, 36.58) * millimeter, "topCenter" : vector(-39.149, -0.7, 27.341) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o45", { "bottomCenter" : vector(-42.976, 1.3, 36.58) * millimeter, "topCenter" : vector(-39.149, 1.3, 27.341) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o46", { "bottomCenter" : vector(-42.976, 3.3, 36.58) * millimeter, "topCenter" : vector(-39.149, 3.3, 27.341) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o47", { "bottomCenter" : vector(-34.58, -0.7, 44.976) * millimeter, "topCenter" : vector(-25.341, -0.7, 41.149) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o48", { "bottomCenter" : vector(-34.58, 1.3, 44.976) * millimeter, "topCenter" : vector(-25.341, 1.3, 41.149) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o49", { "bottomCenter" : vector(-34.58, 3.3, 44.976) * millimeter, "topCenter" : vector(-25.341, 3.3, 41.149) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o50", { "bottomCenter" : vector(-29.988, -0.7, 56.063) * millimeter, "topCenter" : vector(-20.749, -0.7, 52.236) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o51", { "bottomCenter" : vector(-29.988, 1.3, 56.063) * millimeter, "topCenter" : vector(-20.749, 1.3, 52.236) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o52", { "bottomCenter" : vector(-29.988, 3.3, 56.063) * millimeter, "topCenter" : vector(-20.749, 3.3, 52.236) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o53", { "bottomCenter" : vector(-60, -3, 95.4) * millimeter, "topCenter" : vector(-60, -3, 100.6) * millimeter, "radius" : 3.1 * millimeter });
    prog[] = "Abziehen Stufe 5";
    cutAll(context, id + "pkQVLHohlrad_x5", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]), qCreatedBy(C5, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]), "QV L: QV-Getriebe Hohlrad 65 Zaehne innen, Modul 1 (radial M3x8, Kragen mit Steckloechern)", color(0.93, 0.55, 0.2));
}

function pk_pkQVLRitzel(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkQVLRitzel_a0";
    pgOp(context, A0 + "s0", vector(-60, 3.5, 36) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-0.65, -5.21], [-0.757, -6.061], [-0.738, -6.324], [-0.673, -6.59], [-0.576, -6.859], [-0.45, -7.127], [-0.297, -7.394], [0, -7.4], [0.297, -7.394], [0.45, -7.127], [0.576, -6.859], [0.673, -6.59], [0.738, -6.324], [0.757, -6.061], [0.65, -5.21], [1.256, -5.097], [1.845, -4.915], [2.147, -5.718], [2.285, -5.942], [2.466, -6.149], [2.677, -6.341], [2.914, -6.52], [3.173, -6.685], [3.439, -6.552], [3.699, -6.409], [3.711, -6.102], [3.698, -5.806], [3.659, -5.523], [3.592, -5.256], [3.487, -5.015], [2.997, -4.311], [3.481, -3.93], [3.918, -3.495], [4.558, -4.066], [4.785, -4.199], [5.041, -4.298], [5.318, -4.371], [5.61, -4.419], [5.917, -4.445], [6.09, -4.204], [6.254, -3.956], [6.121, -3.679], [5.972, -3.422], [5.806, -3.19], [5.623, -2.985], [5.418, -2.82], [4.657, -2.424], [4.909, -1.862], [5.093, -1.274], [5.926, -1.482], [6.189, -1.495], [6.461, -1.463], [6.74, -1.399], [7.021, -1.306], [7.304, -1.186], [7.346, -0.892], [7.376, -0.597], [7.13, -0.412], [6.878, -0.255], [6.624, -0.126], [6.366, -0.03], [6.108, 0.021], [5.25, 0.018], [5.212, 0.633], [5.102, 1.239], [5.935, 1.442], [6.174, 1.552], [6.401, 1.707], [6.618, 1.893], [6.824, 2.107], [7.019, 2.345], [6.919, 2.624], [6.808, 2.9], [6.505, 2.948], [6.209, 2.971], [5.923, 2.967], [5.651, 2.932], [5.399, 2.857], [4.64, 2.455], [4.321, 2.982], [3.941, 3.468], [4.585, 4.035], [4.745, 4.244], [4.874, 4.487], [4.98, 4.752], [5.063, 5.037], [5.125, 5.338], [4.907, 5.539], [4.681, 5.731], [4.389, 5.633], [4.117, 5.516], [3.866, 5.38], [3.641, 5.222], [3.453, 5.038], [2.968, 4.331], [2.44, 4.649], [1.878, 4.902], [2.185, 5.704], [2.23, 5.963], [2.231, 6.238], [2.201, 6.522], [2.143, 6.813], [2.058, 7.108], [1.771, 7.185], [1.481, 7.25], [1.269, 7.028], [1.082, 6.798], [0.923, 6.56], [0.797, 6.316], [0.716, 6.066], [0.615, 5.214], [0, 5.25], [-0.615, 5.214], [-0.716, 6.066], [-0.797, 6.316], [-0.923, 6.56], [-1.082, 6.798], [-1.269, 7.028], [-1.481, 7.25], [-1.771, 7.185], [-2.058, 7.108], [-2.143, 6.813], [-2.201, 6.522], [-2.231, 6.238], [-2.23, 5.963], [-2.185, 5.704], [-1.878, 4.902], [-2.44, 4.649], [-2.968, 4.331], [-3.453, 5.038], [-3.641, 5.222], [-3.866, 5.38], [-4.117, 5.516], [-4.389, 5.633], [-4.681, 5.731], [-4.907, 5.539], [-5.125, 5.338], [-5.063, 5.037], [-4.98, 4.752], [-4.874, 4.487], [-4.745, 4.244], [-4.585, 4.035], [-3.941, 3.468], [-4.321, 2.982], [-4.64, 2.455], [-5.399, 2.857], [-5.651, 2.932], [-5.923, 2.967], [-6.209, 2.971], [-6.505, 2.948], [-6.808, 2.9], [-6.919, 2.624], [-7.019, 2.345], [-6.824, 2.107], [-6.618, 1.893], [-6.401, 1.707], [-6.174, 1.552], [-5.935, 1.442], [-5.102, 1.239], [-5.212, 0.633], [-5.25, 0.018], [-6.108, 0.021], [-6.366, -0.03], [-6.624, -0.126], [-6.878, -0.255], [-7.13, -0.412], [-7.376, -0.597], [-7.346, -0.892], [-7.304, -1.186], [-7.021, -1.306], [-6.74, -1.399], [-6.461, -1.463], [-6.189, -1.495], [-5.926, -1.482], [-5.093, -1.274], [-4.909, -1.862], [-4.657, -2.424], [-5.418, -2.82], [-5.623, -2.985], [-5.806, -3.19], [-5.972, -3.422], [-6.121, -3.679], [-6.254, -3.956], [-6.09, -4.204], [-5.917, -4.445], [-5.61, -4.419], [-5.318, -4.371], [-5.041, -4.298], [-4.785, -4.199], [-4.558, -4.066], [-3.918, -3.495], [-3.481, -3.93], [-2.997, -4.311], [-3.487, -5.015], [-3.592, -5.256], [-3.659, -5.523], [-3.698, -5.806], [-3.711, -6.102], [-3.699, -6.409], [-3.439, -6.552], [-3.173, -6.685], [-2.914, -6.52], [-2.677, -6.341], [-2.466, -6.149], [-2.285, -5.942], [-2.147, -5.718], [-1.845, -4.915], [-1.256, -5.097]], 19.3);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkQVLRitzel_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkQVLRitzel_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-61.95, -5.9, 36) * millimeter, "topCenter" : vector(-68.7, -5.9, 36) * millimeter, "radius" : 2.1 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(-67.1, -5.9, 36) * millimeter, "topCenter" : vector(-68.7, -5.9, 36) * millimeter, "radius" : 2.5 * millimeter });
    pgOp(context, C1 + "o2", vector(-60, -3.99, 36) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-2.25, -1.581], [-2.071, -1.809], [-1.869, -2.017], [-1.647, -2.202], [-1.406, -2.363], [-1.15, -2.498], [-0.881, -2.605], [-0.602, -2.683], [-0.316, -2.732], [-0.027, -2.75], [0.262, -2.737], [0.549, -2.695], [0.829, -2.622], [1.1, -2.52], [1.359, -2.39], [1.603, -2.234], [1.829, -2.053], [2.035, -1.849], [2.218, -1.625], [2.377, -1.383], [2.509, -1.125], [2.614, -0.855], [2.689, -0.575], [2.735, -0.289], [2.75, 0], [2.735, 0.289], [2.689, 0.575], [2.614, 0.855], [2.509, 1.125], [2.377, 1.383], [2.218, 1.625], [2.035, 1.849], [1.829, 2.053], [1.603, 2.234], [1.359, 2.39], [1.1, 2.52], [0.829, 2.622], [0.549, 2.695], [0.262, 2.737], [-0.027, 2.75], [-0.316, 2.732], [-0.602, 2.683], [-0.881, 2.605], [-1.15, 2.498], [-1.406, 2.363], [-1.647, 2.202], [-1.869, 2.017], [-2.071, 1.809], [-2.25, 1.581]], 12.81);
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(-60, 4.5, 36) * millimeter, "topCenter" : vector(-60, -4, 36) * millimeter, "radius" : 2.9 * millimeter });
    coneOp(context, C1 + "o4", vector(-60, 3.51, 36) * millimeter, vector(-60, 2.9, 36) * millimeter, 3.5, 2.9);
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkQVLRitzel_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "pkQVLRitzel_a2";
    fCuboid(context, A2 + "s0", { "corner1" : vector(-63.05, -5.2, 32.95) * millimeter, "corner2" : vector(-61.8, -5, 39.05) * millimeter });
    fCuboid(context, A2 + "s1", { "corner1" : vector(-63.05, -10.5, 32.95) * millimeter, "corner2" : vector(-61.8, -10.3, 39.05) * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "pkQVLRitzel_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), "QV L: QV-Getriebe Ritzel 13 Zaehne, Modul 1 (NEMA-Welle, 2 Quetschstege, M5-Madenschraube, v2 Zaehne durchgehend, langer Schaft)", color(0.93, 0.55, 0.2));
}

function pk_pkQVLGetriebeplatte(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkQVLGetriebeplatte_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-105, 4, 13.5) * millimeter, "corner2" : vector(-15, 8, 82) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-60, 4.01, 62) * millimeter, "topCenter" : vector(-60, 1, 62) * millimeter, "radius" : 11 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-100, 4.01, 47) * millimeter, "topCenter" : vector(-100, -20, 47) * millimeter, "radius" : 4.5 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(-100, 4.01, 77) * millimeter, "topCenter" : vector(-100, -20, 77) * millimeter, "radius" : 4.5 * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(-20, 4.01, 47) * millimeter, "topCenter" : vector(-20, -20, 47) * millimeter, "radius" : 4.5 * millimeter });
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(-20, 4.01, 77) * millimeter, "topCenter" : vector(-20, -20, 77) * millimeter, "radius" : 4.5 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkQVLGetriebeplatte_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkQVLGetriebeplatte_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-60, 9, 62) * millimeter, "topCenter" : vector(-60, 0, 62) * millimeter, "radius" : 7.25 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(-60, 9, 36) * millimeter, "topCenter" : vector(-60, 3, 36) * millimeter, "radius" : 11.2 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(-75.5, 9, 20.5) * millimeter, "topCenter" : vector(-75.5, 3, 20.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(-100, -6, 47) * millimeter, "topCenter" : vector(-100, -21, 47) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(-75.5, 9, 51.5) * millimeter, "topCenter" : vector(-75.5, 3, 51.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o5", { "bottomCenter" : vector(-100, -6, 77) * millimeter, "topCenter" : vector(-100, -21, 77) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o6", { "bottomCenter" : vector(-44.5, 9, 20.5) * millimeter, "topCenter" : vector(-44.5, 3, 20.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o7", { "bottomCenter" : vector(-20, -6, 47) * millimeter, "topCenter" : vector(-20, -21, 47) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o8", { "bottomCenter" : vector(-44.5, 9, 51.5) * millimeter, "topCenter" : vector(-44.5, 3, 51.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o9", { "bottomCenter" : vector(-20, -6, 77) * millimeter, "topCenter" : vector(-20, -21, 77) * millimeter, "radius" : 1.3 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkQVLGetriebeplatte_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV L: QV-Getriebe Getriebeplatte (Motor, Wellenlager, 4 Pfosten an den Rahmen)", color(0.93, 0.55, 0.2));
}

function pk_pkQVLL6203H(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkQVLL6203H_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-56.5, -29, 62) * millimeter, "topCenter" : vector(-56.5, -41, 62) * millimeter, "radius" : 20 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkQVLL6203H_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkQVLL6203H_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-56.5, -28, 62) * millimeter, "topCenter" : vector(-56.5, -42, 62) * millimeter, "radius" : 8.5 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkQVLL6203H_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV L: Lager 6203 hinten (Dummy)", color(0.65, 0.67, 0.7));
}

function pk_pkQVLL6203V(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkQVLL6203V_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-56.5, -41, 62) * millimeter, "topCenter" : vector(-56.5, -53, 62) * millimeter, "radius" : 20 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkQVLL6203V_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkQVLL6203V_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-56.5, -40, 62) * millimeter, "topCenter" : vector(-56.5, -54, 62) * millimeter, "radius" : 8.5 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkQVLL6203V_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV L: Lager 6203 vorn (Dummy)", color(0.65, 0.67, 0.7));
}

function pk_pkQVLL6200(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkQVLL6200_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-60, -58.2, 62) * millimeter, "topCenter" : vector(-60, -67.2, 62) * millimeter, "radius" : 15 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkQVLL6200_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkQVLL6200_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-60, -57.2, 62) * millimeter, "topCenter" : vector(-60, -68.2, 62) * millimeter, "radius" : 5 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkQVLL6200_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV L: Lager 6200 (Dummy)", color(0.65, 0.67, 0.7));
}

function pk_pkQVLM8(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkQVLM8_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-60, -8, 62) * millimeter, "topCenter" : vector(-60, -67.26, 62) * millimeter, "radius" : 4 * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-60, 2.75, 62) * millimeter, "topCenter" : vector(-60, -8.01, 62) * millimeter, "radius" : 3.5 * millimeter });
    pgOp(context, A0 + "s2", vector(-60, -67.25, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[7.5, 0], [3.75, 6.495], [-3.75, 6.495], [-7.5, 0], [-3.75, -6.495], [3.75, -6.495]], 5.3);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkQVLM8_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV L: M8 x 70 DIN 933 (Stahlkern, Dummy)", color(0.65, 0.67, 0.7));
}

function pk_pkQVLNema(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkQVLNema_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-81.15, 8, 14.85) * millimeter, "corner2" : vector(-38.85, 48, 57.15) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(-68, 36, 4.85) * millimeter, "corner2" : vector(-52, 48, 14.95) * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-60, 8.1, 36) * millimeter, "topCenter" : vector(-60, 6, 36) * millimeter, "radius" : 11 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(-60, 8, 36) * millimeter, "topCenter" : vector(-60, -16, 36) * millimeter, "radius" : 2.5 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkQVLNema_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV L: NEMA 17 (Dummy, mit Stecker und Kabelbogen nach unten)", color(0.3, 0.3, 0.32));
}

function pk_pkRiegelUL(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkRiegelUL_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-110, -20, 2.4) * millimeter, "corner2" : vector(-10, -14, 40) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(-110, -62, 2.4) * millimeter, "corner2" : vector(-10, -19.99, 7.4) * millimeter });
    pgOp(context, A0 + "s2", vector(-110, 0, 0) * millimeter, vector(0, 1, 0), vector(0, 0, 1), [[-14.01, 2.4], [16, 2.4], [-14.01, 38]], 4.5);
    pgOp(context, A0 + "s3", vector(-14.5, 0, 0) * millimeter, vector(0, 1, 0), vector(0, 0, 1), [[-14.01, 2.4], [16, 2.4], [-14.01, 38]], 4.5);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkRiegelUL_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkRiegelUL_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-60, -21, 62) * millimeter, "topCenter" : vector(-60, -13, 62) * millimeter, "radius" : 37.5 * millimeter });
    pgOp(context, C1 + "o1", vector(0, -13, 0) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-14.5, 77], [-14.606, 78.073], [-14.919, 79.105], [-15.427, 80.056], [-16.111, 80.889], [-16.944, 81.573], [-17.895, 82.081], [-18.927, 82.394], [-20, 82.5], [-100, 82.5], [-101.073, 82.394], [-102.105, 82.081], [-103.056, 81.573], [-103.889, 80.889], [-104.573, 80.056], [-105.081, 79.105], [-105.394, 78.073], [-105.5, 77], [-105.5, 47], [-105.394, 45.927], [-105.081, 44.895], [-104.573, 43.944], [-103.889, 43.111], [-103.056, 42.427], [-102.105, 41.919], [-101.073, 41.606], [-100, 41.5], [-20, 41.5], [-18.927, 41.606], [-17.895, 41.919], [-16.944, 42.427], [-16.111, 43.111], [-15.427, 43.944], [-14.919, 44.895], [-14.606, 45.927], [-14.5, 47]], 8);
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(-86, -21, 28.5) * millimeter, "topCenter" : vector(-86, -13, 28.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(-34, -21, 28.5) * millimeter, "topCenter" : vector(-34, -13, 28.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(-95, -25, 1.4) * millimeter, "topCenter" : vector(-95, -25, 8.4) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o5", { "bottomCenter" : vector(-95, -45, 1.4) * millimeter, "topCenter" : vector(-95, -45, 8.4) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o6", { "bottomCenter" : vector(-75, -25, 1.4) * millimeter, "topCenter" : vector(-75, -25, 8.4) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o7", { "bottomCenter" : vector(-75, -45, 1.4) * millimeter, "topCenter" : vector(-75, -45, 8.4) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o8", { "bottomCenter" : vector(-45, -25, 1.4) * millimeter, "topCenter" : vector(-45, -25, 8.4) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o9", { "bottomCenter" : vector(-45, -45, 1.4) * millimeter, "topCenter" : vector(-45, -45, 8.4) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o10", { "bottomCenter" : vector(-25, -25, 1.4) * millimeter, "topCenter" : vector(-25, -25, 8.4) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o11", { "bottomCenter" : vector(-25, -45, 1.4) * millimeter, "topCenter" : vector(-25, -45, 8.4) * millimeter, "radius" : 1.3 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkRiegelUL_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Riegel unten L (mit Fuß)", color(0.78, 0.8, 0.82));
}

function pk_pkRiegelOL(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkRiegelOL_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-110, -20, 84) * millimeter, "corner2" : vector(-10, -14, 106) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(-110, -14.01, 100) * millimeter, "corner2" : vector(-10, -6, 106) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkRiegelOL_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkRiegelOL_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-60, -21, 62) * millimeter, "topCenter" : vector(-60, -13, 62) * millimeter, "radius" : 37.5 * millimeter });
    pgOp(context, C1 + "o1", vector(0, -13, 0) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-14.5, 77], [-14.606, 78.073], [-14.919, 79.105], [-15.427, 80.056], [-16.111, 80.889], [-16.944, 81.573], [-17.895, 82.081], [-18.927, 82.394], [-20, 82.5], [-100, 82.5], [-101.073, 82.394], [-102.105, 82.081], [-103.056, 81.573], [-103.889, 80.889], [-104.573, 80.056], [-105.081, 79.105], [-105.394, 78.073], [-105.5, 77], [-105.5, 47], [-105.394, 45.927], [-105.081, 44.895], [-104.573, 43.944], [-103.889, 43.111], [-103.056, 42.427], [-102.105, 41.919], [-101.073, 41.606], [-100, 41.5], [-20, 41.5], [-18.927, 41.606], [-17.895, 41.919], [-16.944, 42.427], [-16.111, 43.111], [-15.427, 43.944], [-14.919, 44.895], [-14.606, 45.927], [-14.5, 47]], 8);
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(-86, -21, 95.5) * millimeter, "topCenter" : vector(-86, -13, 95.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(-34, -21, 95.5) * millimeter, "topCenter" : vector(-34, -13, 95.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(-95, -15, 97) * millimeter, "topCenter" : vector(-95, -15, 107) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o5", { "bottomCenter" : vector(-25, -15, 97) * millimeter, "topCenter" : vector(-25, -15, 107) * millimeter, "radius" : 1.3 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkRiegelOL_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Riegel oben L (trägt den Zwischenboden mit)", color(0.78, 0.8, 0.82));
}

function pk_pkQVRPlatte(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkQVRPlatte_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(15.5, -26, 20.35) * millimeter, "corner2" : vector(104.5, -20, 103.65) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(34, -31, 20.35) * millimeter, "corner2" : vector(86, -25.99, 23.35) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(34, -31, 100.65) * millimeter, "corner2" : vector(86, -25.99, 103.65) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkQVRPlatte_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkQVRPlatte_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(60, -19, 62) * millimeter, "topCenter" : vector(60, -27, 62) * millimeter, "radius" : 11.2 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(44.5, -19, 46.5) * millimeter, "topCenter" : vector(44.5, -27, 46.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(44.5, -22.8, 46.5) * millimeter, "topCenter" : vector(44.5, -27, 46.5) * millimeter, "radius" : 3.2 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(20, -19, 47) * millimeter, "topCenter" : vector(20, -27, 47) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(44.5, -19, 77.5) * millimeter, "topCenter" : vector(44.5, -27, 77.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o5", { "bottomCenter" : vector(44.5, -22.8, 77.5) * millimeter, "topCenter" : vector(44.5, -27, 77.5) * millimeter, "radius" : 3.2 * millimeter });
    fCylinder(context, C1 + "o6", { "bottomCenter" : vector(20, -19, 77) * millimeter, "topCenter" : vector(20, -27, 77) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o7", { "bottomCenter" : vector(75.5, -19, 46.5) * millimeter, "topCenter" : vector(75.5, -27, 46.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o8", { "bottomCenter" : vector(75.5, -22.8, 46.5) * millimeter, "topCenter" : vector(75.5, -27, 46.5) * millimeter, "radius" : 3.2 * millimeter });
    fCylinder(context, C1 + "o9", { "bottomCenter" : vector(100, -19, 47) * millimeter, "topCenter" : vector(100, -27, 47) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o10", { "bottomCenter" : vector(75.5, -19, 77.5) * millimeter, "topCenter" : vector(75.5, -27, 77.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o11", { "bottomCenter" : vector(75.5, -22.8, 77.5) * millimeter, "topCenter" : vector(75.5, -27, 77.5) * millimeter, "radius" : 3.2 * millimeter });
    fCylinder(context, C1 + "o12", { "bottomCenter" : vector(100, -19, 77) * millimeter, "topCenter" : vector(100, -27, 77) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o13", { "bottomCenter" : vector(34, -19, 28.5) * millimeter, "topCenter" : vector(34, -27, 28.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o14", { "bottomCenter" : vector(34, -19, 28.5) * millimeter, "topCenter" : vector(34, -23.2, 28.5) * millimeter, "radius" : 3.2 * millimeter });
    fCylinder(context, C1 + "o15", { "bottomCenter" : vector(34, -19, 95.5) * millimeter, "topCenter" : vector(34, -27, 95.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o16", { "bottomCenter" : vector(34, -19, 95.5) * millimeter, "topCenter" : vector(34, -23.2, 95.5) * millimeter, "radius" : 3.2 * millimeter });
    fCylinder(context, C1 + "o17", { "bottomCenter" : vector(60, -19, 28.5) * millimeter, "topCenter" : vector(60, -27, 28.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o18", { "bottomCenter" : vector(60, -19, 28.5) * millimeter, "topCenter" : vector(60, -23.2, 28.5) * millimeter, "radius" : 3.2 * millimeter });
    fCylinder(context, C1 + "o19", { "bottomCenter" : vector(60, -19, 95.5) * millimeter, "topCenter" : vector(60, -27, 95.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o20", { "bottomCenter" : vector(60, -19, 95.5) * millimeter, "topCenter" : vector(60, -23.2, 95.5) * millimeter, "radius" : 3.2 * millimeter });
    fCylinder(context, C1 + "o21", { "bottomCenter" : vector(86, -19, 28.5) * millimeter, "topCenter" : vector(86, -27, 28.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o22", { "bottomCenter" : vector(86, -19, 28.5) * millimeter, "topCenter" : vector(86, -23.2, 28.5) * millimeter, "radius" : 3.2 * millimeter });
    fCylinder(context, C1 + "o23", { "bottomCenter" : vector(86, -19, 95.5) * millimeter, "topCenter" : vector(86, -27, 95.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o24", { "bottomCenter" : vector(86, -19, 95.5) * millimeter, "topCenter" : vector(86, -23.2, 95.5) * millimeter, "radius" : 3.2 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkQVRPlatte_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV R: QV-Rahmen v2 Bodenplatte (Anschlagleisten, 6 x M3 von hinten in die Ambosse)", color(0.93, 0.55, 0.2));
}

function pk_pkQVRAmbossO(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkQVRAmbossO_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(24.5, -60, 90.5) * millimeter, "corner2" : vector(95.5, -26, 100.5) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(24.5, -33.181, 86.5) * millimeter, "corner2" : vector(34.5, -31.181, 90.51) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(24.5, -50.819, 86.5) * millimeter, "corner2" : vector(34.5, -48.819, 90.51) * millimeter });
    fCuboid(context, A0 + "s3", { "corner1" : vector(85.5, -33.181, 86.5) * millimeter, "corner2" : vector(95.5, -31.181, 90.51) * millimeter });
    fCuboid(context, A0 + "s4", { "corner1" : vector(85.5, -50.819, 86.5) * millimeter, "corner2" : vector(95.5, -48.819, 90.51) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkQVRAmbossO_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkQVRAmbossO_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(34, -25, 95.5) * millimeter, "topCenter" : vector(34, -38, 95.5) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(60, -25, 95.5) * millimeter, "topCenter" : vector(60, -38, 95.5) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(86, -25, 95.5) * millimeter, "topCenter" : vector(86, -38, 95.5) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(34, -25, 95.5) * millimeter, "topCenter" : vector(34, -61, 95.5) * millimeter, "radius" : 1.3 * millimeter });
    fCuboid(context, C1 + "o4", { "corner1" : vector(26, -30.681, 89.5) * millimeter, "corner2" : vector(30, -28.881, 101.5) * millimeter });
    fCuboid(context, C1 + "o5", { "corner1" : vector(26, -53.119, 89.5) * millimeter, "corner2" : vector(30, -51.319, 101.5) * millimeter });
    fCylinder(context, C1 + "o6", { "bottomCenter" : vector(86, -25, 95.5) * millimeter, "topCenter" : vector(86, -61, 95.5) * millimeter, "radius" : 1.3 * millimeter });
    fCuboid(context, C1 + "o7", { "corner1" : vector(90, -30.681, 89.5) * millimeter, "corner2" : vector(94, -28.881, 101.5) * millimeter });
    fCuboid(context, C1 + "o8", { "corner1" : vector(90, -53.119, 89.5) * millimeter, "corner2" : vector(94, -51.319, 101.5) * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkQVRAmbossO_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV R: QV-Rahmen v2 Amboss oben (10 dick)", color(0.93, 0.55, 0.2));
}

function pk_pkQVRAmbossU(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkQVRAmbossU_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(24.5, -60, 23.5) * millimeter, "corner2" : vector(95.5, -26, 33.5) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(24.5, -33.181, 33.49) * millimeter, "corner2" : vector(34.5, -31.181, 37.5) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(24.5, -50.819, 33.49) * millimeter, "corner2" : vector(34.5, -48.819, 37.5) * millimeter });
    fCuboid(context, A0 + "s3", { "corner1" : vector(85.5, -33.181, 33.49) * millimeter, "corner2" : vector(95.5, -31.181, 37.5) * millimeter });
    fCuboid(context, A0 + "s4", { "corner1" : vector(85.5, -50.819, 33.49) * millimeter, "corner2" : vector(95.5, -48.819, 37.5) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkQVRAmbossU_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkQVRAmbossU_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(34, -25, 28.5) * millimeter, "topCenter" : vector(34, -38, 28.5) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(60, -25, 28.5) * millimeter, "topCenter" : vector(60, -38, 28.5) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(86, -25, 28.5) * millimeter, "topCenter" : vector(86, -38, 28.5) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(34, -25, 28.5) * millimeter, "topCenter" : vector(34, -61, 28.5) * millimeter, "radius" : 1.3 * millimeter });
    fCuboid(context, C1 + "o4", { "corner1" : vector(26, -30.681, 22.5) * millimeter, "corner2" : vector(30, -28.881, 34.5) * millimeter });
    fCuboid(context, C1 + "o5", { "corner1" : vector(26, -53.119, 22.5) * millimeter, "corner2" : vector(30, -51.319, 34.5) * millimeter });
    fCylinder(context, C1 + "o6", { "bottomCenter" : vector(86, -25, 28.5) * millimeter, "topCenter" : vector(86, -61, 28.5) * millimeter, "radius" : 1.3 * millimeter });
    fCuboid(context, C1 + "o7", { "corner1" : vector(90, -30.681, 22.5) * millimeter, "corner2" : vector(94, -28.881, 34.5) * millimeter });
    fCuboid(context, C1 + "o8", { "corner1" : vector(90, -53.119, 22.5) * millimeter, "corner2" : vector(94, -51.319, 34.5) * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkQVRAmbossU_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV R: QV-Rahmen v2 Amboss unten (gleiches Teil, 180° gedreht)", color(0.93, 0.55, 0.2));
}

function pk_pkQVRSteg(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkQVRSteg_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(24.5, -67.2, 20.35) * millimeter, "corner2" : vector(95.5, -60, 103.65) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(34, -60.01, 20.35) * millimeter, "corner2" : vector(86, -55, 23.35) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(34, -60.01, 100.65) * millimeter, "corner2" : vector(86, -55, 103.65) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkQVRSteg_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkQVRSteg_c1";
    fCuboid(context, C1 + "o0", { "corner1" : vector(35.5, -68.2, 34) * millimeter, "corner2" : vector(84.5, -59, 90) * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkQVRSteg_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "pkQVRSteg_a2";
    fCuboid(context, A2 + "s0", { "corner1" : vector(51, -67.2, 33.9) * millimeter, "corner2" : vector(69, -60, 90.1) * millimeter });
    fCylinder(context, A2 + "s1", { "bottomCenter" : vector(60, -57, 62) * millimeter, "topCenter" : vector(60, -67.2, 62) * millimeter, "radius" : 18 * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "pkQVRSteg_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 3";
    const C3 = id + "pkQVRSteg_c3";
    fCylinder(context, C3 + "o0", { "bottomCenter" : vector(60, -58.2, 62) * millimeter, "topCenter" : vector(60, -68.2, 62) * millimeter, "radius" : 15.15 * millimeter });
    fCylinder(context, C3 + "o1", { "bottomCenter" : vector(60, -56, 62) * millimeter, "topCenter" : vector(60, -58.21, 62) * millimeter, "radius" : 12.25 * millimeter });
    coneOp(context, C3 + "o2", vector(60, -66.6, 62) * millimeter, vector(60, -67.21, 62) * millimeter, 15.15, 15.75);
    fCylinder(context, C3 + "o3", { "bottomCenter" : vector(34, -59, 28.5) * millimeter, "topCenter" : vector(34, -68.2, 28.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o4", { "bottomCenter" : vector(34, -59, 95.5) * millimeter, "topCenter" : vector(34, -68.2, 95.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o5", { "bottomCenter" : vector(86, -59, 28.5) * millimeter, "topCenter" : vector(86, -68.2, 28.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o6", { "bottomCenter" : vector(86, -59, 95.5) * millimeter, "topCenter" : vector(86, -68.2, 95.5) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 3";
    cutAll(context, id + "pkQVRSteg_x3", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), qCreatedBy(C3, EntityType.BODY));
    prog[] = "Körper Stufe 4";
    const A4 = id + "pkQVRSteg_a4";
    pgOp(context, A4 + "s0", vector(60, -58.2, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[13.154, 7.017], [13.543, 7.242], [13.043, 8.108], [12.654, 7.883]], 8.2);
    pgOp(context, A4 + "s1", vector(60, -58.2, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[0.5, 14.9], [0.5, 15.35], [-0.5, 15.35], [-0.5, 14.9]], 8.2);
    pgOp(context, A4 + "s2", vector(60, -58.2, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-12.654, 7.883], [-13.043, 8.108], [-13.543, 7.242], [-13.154, 7.017]], 8.2);
    pgOp(context, A4 + "s3", vector(60, -58.2, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-13.154, -7.017], [-13.543, -7.242], [-13.043, -8.108], [-12.654, -7.883]], 8.2);
    pgOp(context, A4 + "s4", vector(60, -58.2, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-0.5, -14.9], [-0.5, -15.35], [0.5, -15.35], [0.5, -14.9]], 8.2);
    pgOp(context, A4 + "s5", vector(60, -58.2, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[12.654, -7.883], [13.043, -8.108], [13.543, -7.242], [13.154, -7.017]], 8.2);
    prog[] = "Vereinigen Stufe 4";
    unionAll(context, id + "pkQVRSteg_u4", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]), "QV R: QV-Rahmen v2 Steg vorn mit Gegenlager 6200 (7,2 dick)", color(0.93, 0.55, 0.2));
}

function pk_pkQVRWelle(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkQVRWelle_a0";
    coneOp(context, A0 + "s0", vector(60, 7.8, 62) * millimeter, vector(60, 7.4, 62) * millimeter, 6.6, 7);
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(60, 7.41, 62) * millimeter, "topCenter" : vector(60, -7.2, 62) * millimeter, "radius" : 7 * millimeter });
    coneOp(context, A0 + "s2", vector(60, -7.1, 62) * millimeter, vector(60, -11, 62) * millimeter, 7, 10.9);
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(60, -10.99, 62) * millimeter, "topCenter" : vector(60, -29, 62) * millimeter, "radius" : 10.9 * millimeter });
    coneOp(context, A0 + "s4", vector(63.5, -27.6, 62) * millimeter, vector(63.5, -29, 62) * millimeter, 7.05, 8.45);
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(63.5, -28.99, 62) * millimeter, "topCenter" : vector(63.5, -52.8, 62) * millimeter, "radius" : 8.45 * millimeter });
    pgOp(context, A0 + "s6", vector(60, -52.79, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-4.794, -1.329], [-4.601, -1.892], [-4.343, -2.427], [-4.022, -2.928], [-3.644, -3.387], [-3.213, -3.798], [-2.737, -4.154], [-2.222, -4.451], [-1.675, -4.685], [-1.104, -4.851], [-0.517, -4.948], [0.077, -4.974], [0.671, -4.93], [1.254, -4.814], [1.82, -4.63], [2.359, -4.38], [2.865, -4.067], [3.33, -3.696], [3.748, -3.272], [4.111, -2.801], [4.416, -2.291], [4.658, -1.747], [4.833, -1.179], [4.939, -0.594], [4.975, 0], [4.939, 0.594], [4.833, 1.179], [4.658, 1.747], [4.416, 2.291], [4.111, 2.801], [3.748, 3.272], [3.33, 3.696], [2.865, 4.067], [2.359, 4.38], [1.82, 4.63], [1.254, 4.814], [0.671, 4.93], [0.077, 4.974], [-0.517, 4.948], [-1.104, 4.851], [-1.675, 4.685], [-2.222, 4.451], [-2.737, 4.154], [-3.213, 3.798], [-3.644, 3.387], [-4.022, 2.928], [-4.343, 2.427], [-4.601, 1.892], [-4.794, 1.329], [-4.811, 1.219], [-4.827, 1.109], [-4.84, 0.999], [-4.853, 0.888], [-4.864, 0.777], [-4.873, 0.667], [-4.882, 0.556], [-4.888, 0.445], [-4.893, 0.334], [-4.897, 0.222], [-4.899, 0.111], [-4.9, 0], [-4.899, -0.111], [-4.897, -0.222], [-4.893, -0.334], [-4.888, -0.445], [-4.882, -0.556], [-4.873, -0.667], [-4.864, -0.777], [-4.853, -0.888], [-4.84, -0.999], [-4.827, -1.109], [-4.811, -1.219]], 14.11);
    pgOp(context, A0 + "s7", vector(60, -59, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[4.775, -0.45], [5.095, -0.45], [5.095, 0.45], [4.775, 0.45]], 7.1);
    pgOp(context, A0 + "s8", vector(60, -59, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-0.801, 4.729], [-0.884, 5.038], [-1.753, 4.805], [-1.671, 4.496]], 7.1);
    pgOp(context, A0 + "s9", vector(60, -59, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-1.671, -4.496], [-1.753, -4.805], [-0.884, -5.038], [-0.801, -4.729]], 7.1);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkQVRWelle_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkQVRWelle_c1";
    fCuboid(context, C1 + "o0", { "corner1" : vector(68.5, -19.4, 48) * millimeter, "corner2" : vector(74, -6.5, 76) * millimeter });
    fCuboid(context, C1 + "o1", { "corner1" : vector(46, -19.4, 48) * millimeter, "corner2" : vector(51.5, -6.5, 76) * millimeter });
    pgOp(context, C1 + "o2", vector(60, -28.4, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[6.786, 10.498], [5.623, 11.164], [4.396, 11.701], [3.119, 12.105], [1.805, 12.369], [0.471, 12.491], [-0.869, 12.47], [-2.198, 12.305], [-3.503, 11.999], [-4.767, 11.555], [-5.976, 10.979], [-7.117, 10.276], [-8.176, 9.456], [-9.141, 8.526], [-10.001, 7.499], [-10.746, 6.386], [-11.368, 5.199], [-11.859, 3.952], [-12.214, 2.66], [-12.428, 1.338], [-12.5, 0], [-12.428, -1.338], [-12.214, -2.66], [-11.859, -3.952], [-11.368, -5.199], [-10.746, -6.386], [-10.001, -7.499], [-9.141, -8.526], [-8.176, -9.456], [-7.117, -10.276], [-5.976, -10.979], [-4.767, -11.555], [-3.503, -11.999], [-2.198, -12.305], [-0.869, -12.47], [0.471, -12.491], [1.805, -12.369], [3.119, -12.105], [4.396, -11.701], [5.623, -11.164], [6.786, -10.498], [5.789, -10.759], [4.772, -10.926], [3.744, -10.997], [2.714, -10.972], [1.691, -10.85], [0.684, -10.633], [-0.299, -10.323], [-1.248, -9.922], [-2.156, -9.435], [-3.014, -8.864], [-3.814, -8.216], [-4.551, -7.495], [-5.217, -6.709], [-5.807, -5.864], [-6.315, -4.967], [-6.736, -4.027], [-7.068, -3.052], [-7.307, -2.05], [-7.452, -1.029], [-7.5, 0], [-7.452, 1.029], [-7.307, 2.05], [-7.068, 3.052], [-6.736, 4.027], [-6.315, 4.967], [-5.807, 5.864], [-5.217, 6.709], [-4.551, 7.495], [-3.814, 8.216], [-3.014, 8.864], [-2.156, 9.435], [-1.248, 9.922], [-0.299, 10.323], [0.684, 10.633], [1.691, 10.85], [2.714, 10.972], [3.744, 10.997], [4.772, 10.926], [5.789, 10.759]], 0.61);
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(60, -3, 65.8) * millimeter, "topCenter" : vector(60, -3, 70) * millimeter, "radius" : 1.6 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(60, -8, 62) * millimeter, "topCenter" : vector(60, -53.01, 62) * millimeter, "radius" : 4.15 * millimeter });
    fCylinder(context, C1 + "o5", { "bottomCenter" : vector(60, -53, 62) * millimeter, "topCenter" : vector(60, -67.9, 62) * millimeter, "radius" : 4 * millimeter });
    fCylinder(context, C1 + "o6", { "bottomCenter" : vector(60, 4.25, 62) * millimeter, "topCenter" : vector(60, -8.01, 62) * millimeter, "radius" : 3.6 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkQVRWelle_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV R: QV-Getriebe Welle mit Zapfen fuer 6200 (ein Teil, Exzenter e 3,5, M8-Kern)", color(0.93, 0.55, 0.2));
}

function pk_pkQVRRing(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkQVRRing_a0";
    pgOp(context, A0 + "s0", vector(60, -53, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-7.5, 0], [-7.494, -0.36], [-7.476, -0.719], [-7.447, -1.078], [-7.406, -1.436], [-7.353, -1.792], [-7.289, -2.146], [-7.213, -2.498], [-7.125, -2.847], [-7.026, -3.193], [-6.916, -3.536], [-6.795, -3.875], [-6.663, -4.21], [-6.519, -4.54], [-6.366, -4.865], [-6.201, -5.185], [-6.026, -5.5], [-5.841, -5.809], [-5.646, -6.111], [-5.441, -6.407], [-5.227, -6.696], [-5.003, -6.978], [-4.77, -7.253], [-4.529, -7.519], [-4.278, -7.778], [-4.019, -8.028], [-3.753, -8.27], [-3.478, -8.503], [-3.196, -8.727], [-2.907, -8.941], [-2.611, -9.146], [-2.309, -9.341], [-2, -9.526], [-1.685, -9.701], [-1.365, -9.866], [-1.04, -10.02], [-0.71, -10.163], [-0.375, -10.295], [-0.036, -10.416], [0.307, -10.526], [0.653, -10.625], [1.002, -10.713], [1.354, -10.789], [1.708, -10.853], [2.064, -10.906], [2.422, -10.947], [2.781, -10.976], [3.14, -10.994], [3.5, -11], [3.86, -10.994], [4.219, -10.976], [4.578, -10.947], [4.936, -10.906], [5.292, -10.853], [5.646, -10.789], [5.998, -10.713], [6.347, -10.625], [6.693, -10.526], [7.036, -10.416], [7.375, -10.295], [7.71, -10.163], [8.04, -10.02], [8.365, -9.866], [8.685, -9.701], [9, -9.526], [9.309, -9.341], [9.611, -9.146], [9.907, -8.941], [10.196, -8.727], [10.478, -8.503], [10.753, -8.27], [11.02, -8.028], [11.278, -7.778], [11.528, -7.519], [11.77, -7.253], [12.003, -6.978], [12.227, -6.696], [12.441, -6.407], [12.646, -6.111], [12.841, -5.809], [13.026, -5.5], [13.201, -5.185], [13.366, -4.865], [13.52, -4.54], [13.663, -4.21], [13.795, -3.875], [13.916, -3.536], [14.026, -3.193], [14.125, -2.847], [14.213, -2.498], [14.289, -2.146], [14.353, -1.792], [14.406, -1.436], [14.447, -1.078], [14.476, -0.719], [14.494, -0.36], [14.5, 0], [14.494, 0.36], [14.476, 0.719], [14.447, 1.078], [14.406, 1.436], [14.353, 1.792], [14.289, 2.146], [14.213, 2.498], [14.125, 2.847], [14.026, 3.193], [13.916, 3.536], [13.795, 3.875], [13.663, 4.21], [13.52, 4.54], [13.366, 4.865], [13.201, 5.185], [13.026, 5.5], [12.841, 5.809], [12.646, 6.111], [12.441, 6.407], [12.227, 6.696], [12.003, 6.978], [11.77, 7.253], [11.528, 7.519], [11.278, 7.778], [11.02, 8.028], [10.753, 8.27], [10.478, 8.503], [10.196, 8.727], [9.907, 8.941], [9.611, 9.146], [9.309, 9.341], [9, 9.526], [8.685, 9.701], [8.365, 9.866], [8.04, 10.02], [7.71, 10.163], [7.375, 10.295], [7.036, 10.416], [6.693, 10.526], [6.347, 10.625], [5.998, 10.713], [5.646, 10.789], [5.292, 10.853], [4.936, 10.906], [4.578, 10.947], [4.219, 10.976], [3.86, 10.994], [3.5, 11], [3.14, 10.994], [2.781, 10.976], [2.422, 10.947], [2.064, 10.906], [1.708, 10.853], [1.354, 10.789], [1.002, 10.713], [0.653, 10.625], [0.307, 10.526], [-0.036, 10.416], [-0.375, 10.295], [-0.71, 10.163], [-1.04, 10.02], [-1.365, 9.866], [-1.685, 9.701], [-2, 9.526], [-2.309, 9.341], [-2.611, 9.146], [-2.907, 8.941], [-3.196, 8.727], [-3.478, 8.503], [-3.753, 8.27], [-4.019, 8.028], [-4.278, 7.778], [-4.529, 7.519], [-4.77, 7.253], [-5.003, 6.978], [-5.227, 6.696], [-5.441, 6.407], [-5.646, 6.111], [-5.841, 5.809], [-6.026, 5.5], [-6.201, 5.185], [-6.366, 4.865], [-6.519, 4.54], [-6.663, 4.21], [-6.795, 3.875], [-6.916, 3.536], [-7.026, 3.193], [-7.125, 2.847], [-7.213, 2.498], [-7.289, 2.146], [-7.353, 1.792], [-7.406, 1.436], [-7.447, 1.078], [-7.476, 0.719], [-7.494, 0.36]], 3.3);
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(60, -56.29, 62) * millimeter, "topCenter" : vector(60, -58, 62) * millimeter, "radius" : 6.75 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkQVRRing_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkQVRRing_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(60, -52, 62) * millimeter, "topCenter" : vector(60, -59, 62) * millimeter, "radius" : 5.3 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkQVRRing_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV R: QV Distanzring zwischen 6203 und 6200 (lose, e 3,5)", color(0.93, 0.55, 0.2));
}

function pk_pkQVRHuelse(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkQVRHuelse_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(63.5, -29, 62) * millimeter, "topCenter" : vector(63.5, -54, 62) * millimeter, "radius" : 22.7 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkQVRHuelse_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkQVRHuelse_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(63.5, -28, 62) * millimeter, "topCenter" : vector(63.5, -53, 62) * millimeter, "radius" : 20.2 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(63.5, -52, 62) * millimeter, "topCenter" : vector(63.5, -55, 62) * millimeter, "radius" : 17.5 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkQVRHuelse_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV R: QV Lagerhuelse weit (Wand 2,5, ueber beide 6203)", color(0.93, 0.55, 0.2));
}

function pk_pkQVRHohlrad(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkQVRHohlrad_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(60, -8.4, 62) * millimeter, "topCenter" : vector(60, -19.4, 62) * millimeter, "radius" : 36.5 * millimeter });
    coneOp(context, A0 + "s1", vector(60, -8.4, 62) * millimeter, vector(60, -9.5, 62) * millimeter, 37.6, 36.5);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkQVRHohlrad_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkQVRHohlrad_c1";
    pgOp(context, C1 + "o0", vector(60, -8.3, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-1.056, -31.832], [-0.947, -32.216], [-0.823, -32.6], [-0.682, -32.983], [-0.528, -33.366], [-0.36, -33.748], [0, -33.75], [0.36, -33.748], [0.528, -33.366], [0.682, -32.983], [0.823, -32.6], [0.947, -32.216], [1.056, -31.832], [1.539, -31.813], [2.021, -31.786], [2.166, -32.157], [2.328, -32.527], [2.504, -32.895], [2.695, -33.261], [2.899, -33.625], [3.257, -33.592], [3.616, -33.556], [3.746, -33.159], [3.863, -32.763], [3.965, -32.368], [4.052, -31.974], [4.123, -31.582], [4.602, -31.516], [5.08, -31.442], [5.26, -31.798], [5.456, -32.15], [5.667, -32.5], [5.892, -32.846], [6.13, -33.188], [6.484, -33.121], [6.837, -33.05], [6.929, -32.643], [7.007, -32.237], [7.071, -31.834], [7.119, -31.434], [7.152, -31.037], [7.622, -30.924], [8.091, -30.805], [8.304, -31.142], [8.534, -31.474], [8.777, -31.801], [9.035, -32.124], [9.305, -32.442], [9.651, -32.341], [9.995, -32.236], [10.047, -31.822], [10.085, -31.411], [10.11, -31.003], [10.12, -30.6], [10.114, -30.201], [10.571, -30.044], [11.026, -29.881], [11.271, -30.195], [11.531, -30.503], [11.806, -30.805], [12.093, -31.102], [12.393, -31.392], [12.727, -31.258], [13.06, -31.121], [13.071, -30.703], [13.07, -30.291], [13.055, -29.883], [13.026, -29.48], [12.982, -29.084], [13.422, -28.884], [13.858, -28.677], [14.133, -28.966], [14.421, -29.248], [14.724, -29.522], [15.038, -29.789], [15.365, -30.05], [15.684, -29.884], [16.002, -29.715], [15.973, -29.299], [15.932, -28.888], [15.878, -28.483], [15.81, -28.086], [15.728, -27.696], [16.147, -27.454], [16.561, -27.206], [16.862, -27.467], [17.177, -27.719], [17.504, -27.963], [17.843, -28.199], [18.193, -28.427], [18.495, -28.231], [18.796, -28.032], [18.727, -27.62], [18.646, -27.215], [18.553, -26.818], [18.447, -26.429], [18.328, -26.048], [18.721, -25.767], [19.11, -25.48], [19.434, -25.711], [19.772, -25.932], [20.121, -26.143], [20.481, -26.345], [20.852, -26.538], [21.134, -26.314], [21.413, -26.087], [21.305, -25.684], [21.186, -25.289], [21.055, -24.902], [20.912, -24.525], [20.756, -24.158], [21.12, -23.84], [21.48, -23.517], [21.825, -23.716], [22.183, -23.903], [22.551, -24.079], [22.928, -24.245], [23.316, -24.402], [23.575, -24.151], [23.831, -23.899], [23.684, -23.508], [23.527, -23.126], [23.36, -22.754], [23.181, -22.392], [22.991, -22.042], [23.323, -21.69], [23.649, -21.334], [24.012, -21.498], [24.386, -21.65], [24.769, -21.79], [25.162, -21.919], [25.562, -22.037], [25.796, -21.763], [26.026, -21.487], [25.843, -21.112], [25.649, -20.747], [25.447, -20.393], [25.234, -20.05], [25.011, -19.72], [25.307, -19.338], [25.598, -18.952], [25.975, -19.081], [26.362, -19.196], [26.757, -19.298], [27.16, -19.389], [27.57, -19.467], [27.776, -19.172], [27.979, -18.875], [27.759, -18.519], [27.532, -18.175], [27.296, -17.842], [27.052, -17.521], [26.797, -17.214], [27.056, -16.805], [27.307, -16.393], [27.695, -16.485], [28.091, -16.562], [28.494, -16.626], [28.904, -16.677], [29.32, -16.716], [29.496, -16.402], [29.67, -16.086], [29.417, -15.754], [29.158, -15.433], [28.891, -15.124], [28.616, -14.829], [28.334, -14.547], [28.551, -14.116], [28.762, -13.681], [29.157, -13.735], [29.559, -13.773], [29.966, -13.798], [30.379, -13.809], [30.796, -13.808], [30.942, -13.479], [31.084, -13.148], [30.8, -12.841], [30.511, -12.546], [30.216, -12.265], [29.914, -11.997], [29.605, -11.745], [29.78, -11.294], [29.948, -10.841], [30.346, -10.856], [30.75, -10.856], [31.158, -10.841], [31.57, -10.813], [31.985, -10.771], [32.098, -10.429], [32.208, -10.086], [31.896, -9.808], [31.579, -9.543], [31.258, -9.292], [30.932, -9.054], [30.601, -8.832], [30.731, -8.367], [30.855, -7.9], [31.253, -7.877], [31.654, -7.838], [32.059, -7.784], [32.466, -7.715], [32.875, -7.634], [32.955, -7.283], [33.031, -6.931], [32.694, -6.684], [32.353, -6.451], [32.009, -6.231], [31.662, -6.027], [31.31, -5.838], [31.395, -5.362], [31.473, -4.885], [31.867, -4.824], [32.263, -4.746], [32.66, -4.653], [33.059, -4.546], [33.459, -4.425], [33.504, -4.068], [33.545, -3.71], [33.186, -3.498], [32.825, -3.298], [32.461, -3.113], [32.095, -2.943], [31.728, -2.789], [31.766, -2.307], [31.798, -1.825], [32.184, -1.726], [32.57, -1.61], [32.957, -1.479], [33.343, -1.334], [33.73, -1.175], [33.74, -0.816], [33.747, -0.456], [33.369, -0.278], [32.99, -0.115], [32.61, 0.035], [32.23, 0.169], [31.849, 0.286], [31.841, 0.77], [31.825, 1.253], [32.2, 1.389], [32.574, 1.541], [32.946, 1.708], [33.316, 1.89], [33.685, 2.085], [33.661, 2.445], [33.633, 2.804], [33.24, 2.944], [32.847, 3.07], [32.454, 3.182], [32.063, 3.279], [31.672, 3.359], [31.618, 3.839], [31.556, 4.318], [31.916, 4.49], [32.273, 4.678], [32.627, 4.88], [32.978, 5.097], [33.327, 5.327], [33.268, 5.682], [33.206, 6.037], [32.801, 6.138], [32.397, 6.226], [31.996, 6.299], [31.597, 6.358], [31.2, 6.4], [31.1, 6.873], [30.992, 7.344], [31.333, 7.549], [31.671, 7.771], [32.004, 8.006], [32.333, 8.256], [32.657, 8.518], [32.565, 8.866], [32.468, 9.213], [32.055, 9.275], [31.645, 9.323], [31.238, 9.358], [30.836, 9.377], [30.437, 9.382], [30.291, 9.842], [30.138, 10.301], [30.459, 10.538], [30.773, 10.791], [31.082, 11.058], [31.385, 11.338], [31.683, 11.631], [31.557, 11.968], [31.427, 12.304], [31.01, 12.325], [30.598, 12.334], [30.189, 12.329], [29.787, 12.31], [29.39, 12.275], [29.2, 12.72], [29.003, 13.161], [29.299, 13.429], [29.588, 13.71], [29.869, 14.006], [30.144, 14.314], [30.412, 14.634], [30.254, 14.958], [30.093, 15.28], [29.676, 15.261], [29.264, 15.23], [28.859, 15.185], [28.459, 15.127], [28.067, 15.055], [27.836, 15.479], [27.598, 15.899], [27.866, 16.194], [28.126, 16.502], [28.378, 16.823], [28.622, 17.157], [28.858, 17.501], [28.669, 17.808], [28.478, 18.113], [28.064, 18.054], [27.658, 17.983], [27.258, 17.9], [26.867, 17.803], [26.483, 17.693], [26.212, 18.093], [25.934, 18.488], [26.173, 18.808], [26.402, 19.14], [26.622, 19.484], [26.832, 19.839], [27.034, 20.204], [26.817, 20.492], [26.597, 20.777], [26.191, 20.678], [25.793, 20.568], [25.404, 20.447], [25.023, 20.313], [24.652, 20.166], [24.343, 20.538], [24.029, 20.905], [24.236, 21.246], [24.432, 21.599], [24.617, 21.962], [24.792, 22.336], [24.958, 22.719], [24.714, 22.984], [24.467, 23.247], [24.073, 23.109], [23.688, 22.962], [23.311, 22.803], [22.946, 22.633], [22.591, 22.452], [22.248, 22.792], [21.899, 23.127], [22.072, 23.486], [22.233, 23.856], [22.383, 24.235], [22.521, 24.625], [22.649, 25.022], [22.38, 25.262], [22.11, 25.5], [21.73, 25.325], [21.361, 25.141], [21.002, 24.947], [20.654, 24.742], [20.319, 24.527], [19.944, 24.833], [19.565, 25.132], [19.703, 25.506], [19.827, 25.89], [19.939, 26.283], [20.039, 26.683], [20.128, 27.091], [19.838, 27.304], [19.545, 27.514], [19.185, 27.304], [18.835, 27.085], [18.496, 26.857], [18.17, 26.62], [17.856, 26.374], [17.454, 26.642], [17.048, 26.903], [17.149, 27.289], [17.236, 27.683], [17.309, 28.084], [17.37, 28.493], [17.419, 28.907], [17.11, 29.091], [16.799, 29.272], [16.46, 29.028], [16.133, 28.776], [15.818, 28.517], [15.516, 28.25], [15.228, 27.974], [14.801, 28.202], [14.372, 28.423], [14.435, 28.817], [14.483, 29.217], [14.518, 29.624], [14.539, 30.036], [14.548, 30.453], [14.222, 30.607], [13.895, 30.757], [13.582, 30.481], [13.28, 30.199], [12.992, 29.91], [12.717, 29.615], [12.457, 29.313], [12.011, 29.499], [11.562, 29.677], [11.586, 30.075], [11.596, 30.479], [11.591, 30.887], [11.573, 31.299], [11.541, 31.715], [11.202, 31.837], [10.862, 31.954], [10.576, 31.65], [10.303, 31.34], [10.044, 31.025], [9.799, 30.704], [9.569, 30.378], [9.107, 30.52], [8.643, 30.655], [8.63, 31.053], [8.6, 31.456], [8.556, 31.861], [8.498, 32.27], [8.426, 32.681], [8.077, 32.769], [7.727, 32.854], [7.472, 32.523], [7.231, 32.188], [7.003, 31.849], [6.79, 31.507], [6.593, 31.16], [6.119, 31.257], [5.644, 31.346], [5.592, 31.741], [5.524, 32.139], [5.441, 32.538], [5.344, 32.939], [5.232, 33.342], [4.877, 33.396], [4.52, 33.446], [4.298, 33.092], [4.09, 32.735], [3.896, 32.376], [3.717, 32.015], [3.555, 31.651], [3.074, 31.701], [2.593, 31.744], [2.503, 32.133], [2.397, 32.522], [2.275, 32.911], [2.139, 33.301], [1.99, 33.691], [1.631, 33.711], [1.271, 33.726], [1.085, 33.352], [0.912, 32.977], [0.753, 32.601], [0.61, 32.224], [0.483, 31.846], [0, 31.85], [-0.483, 31.846], [-0.61, 32.224], [-0.753, 32.601], [-0.912, 32.977], [-1.085, 33.352], [-1.271, 33.726], [-1.631, 33.711], [-1.99, 33.691], [-2.139, 33.301], [-2.275, 32.911], [-2.397, 32.522], [-2.503, 32.133], [-2.593, 31.744], [-3.074, 31.701], [-3.555, 31.651], [-3.717, 32.015], [-3.896, 32.376], [-4.09, 32.735], [-4.298, 33.092], [-4.52, 33.446], [-4.877, 33.396], [-5.232, 33.342], [-5.344, 32.939], [-5.441, 32.538], [-5.524, 32.139], [-5.592, 31.741], [-5.644, 31.346], [-6.119, 31.257], [-6.593, 31.16], [-6.79, 31.507], [-7.003, 31.849], [-7.231, 32.188], [-7.472, 32.523], [-7.727, 32.854], [-8.077, 32.769], [-8.426, 32.681], [-8.498, 32.27], [-8.556, 31.861], [-8.6, 31.456], [-8.63, 31.053], [-8.643, 30.655], [-9.107, 30.52], [-9.569, 30.378], [-9.799, 30.704], [-10.044, 31.025], [-10.303, 31.34], [-10.576, 31.65], [-10.862, 31.954], [-11.202, 31.837], [-11.541, 31.715], [-11.573, 31.299], [-11.591, 30.887], [-11.596, 30.479], [-11.586, 30.075], [-11.562, 29.677], [-12.011, 29.499], [-12.457, 29.313], [-12.717, 29.615], [-12.992, 29.91], [-13.28, 30.199], [-13.582, 30.481], [-13.895, 30.757], [-14.222, 30.607], [-14.548, 30.453], [-14.539, 30.036], [-14.518, 29.624], [-14.483, 29.217], [-14.435, 28.817], [-14.372, 28.423], [-14.801, 28.202], [-15.228, 27.974], [-15.516, 28.25], [-15.818, 28.517], [-16.133, 28.776], [-16.46, 29.028], [-16.799, 29.272], [-17.11, 29.091], [-17.419, 28.907], [-17.37, 28.493], [-17.309, 28.084], [-17.236, 27.683], [-17.149, 27.289], [-17.048, 26.903], [-17.454, 26.642], [-17.856, 26.374], [-18.17, 26.62], [-18.496, 26.857], [-18.835, 27.085], [-19.185, 27.304], [-19.545, 27.514], [-19.838, 27.304], [-20.128, 27.091], [-20.039, 26.683], [-19.939, 26.283], [-19.827, 25.89], [-19.703, 25.506], [-19.565, 25.132], [-19.944, 24.833], [-20.319, 24.527], [-20.654, 24.742], [-21.002, 24.947], [-21.361, 25.141], [-21.73, 25.325], [-22.11, 25.5], [-22.38, 25.262], [-22.649, 25.022], [-22.521, 24.625], [-22.383, 24.235], [-22.233, 23.856], [-22.072, 23.486], [-21.899, 23.127], [-22.248, 22.792], [-22.591, 22.452], [-22.946, 22.633], [-23.311, 22.803], [-23.688, 22.962], [-24.073, 23.109], [-24.467, 23.247], [-24.714, 22.984], [-24.958, 22.719], [-24.792, 22.336], [-24.617, 21.962], [-24.432, 21.599], [-24.236, 21.246], [-24.029, 20.905], [-24.343, 20.538], [-24.652, 20.166], [-25.023, 20.313], [-25.404, 20.447], [-25.793, 20.568], [-26.191, 20.678], [-26.597, 20.777], [-26.817, 20.492], [-27.034, 20.204], [-26.832, 19.839], [-26.622, 19.484], [-26.402, 19.14], [-26.173, 18.808], [-25.934, 18.488], [-26.212, 18.093], [-26.483, 17.693], [-26.867, 17.803], [-27.258, 17.9], [-27.658, 17.983], [-28.064, 18.054], [-28.478, 18.113], [-28.669, 17.808], [-28.858, 17.501], [-28.622, 17.157], [-28.378, 16.823], [-28.126, 16.502], [-27.866, 16.194], [-27.598, 15.899], [-27.836, 15.479], [-28.067, 15.055], [-28.459, 15.127], [-28.859, 15.185], [-29.264, 15.23], [-29.676, 15.261], [-30.093, 15.28], [-30.254, 14.958], [-30.412, 14.634], [-30.144, 14.314], [-29.869, 14.006], [-29.588, 13.71], [-29.299, 13.429], [-29.003, 13.161], [-29.2, 12.72], [-29.39, 12.275], [-29.787, 12.31], [-30.189, 12.329], [-30.598, 12.334], [-31.01, 12.325], [-31.427, 12.304], [-31.557, 11.968], [-31.683, 11.631], [-31.385, 11.338], [-31.082, 11.058], [-30.773, 10.791], [-30.459, 10.538], [-30.138, 10.301], [-30.291, 9.842], [-30.437, 9.382], [-30.836, 9.377], [-31.238, 9.358], [-31.645, 9.323], [-32.055, 9.275], [-32.468, 9.213], [-32.565, 8.866], [-32.657, 8.518], [-32.333, 8.256], [-32.004, 8.006], [-31.671, 7.771], [-31.333, 7.549], [-30.992, 7.344], [-31.1, 6.873], [-31.2, 6.4], [-31.597, 6.358], [-31.996, 6.299], [-32.397, 6.226], [-32.801, 6.138], [-33.206, 6.037], [-33.268, 5.682], [-33.327, 5.327], [-32.978, 5.097], [-32.627, 4.88], [-32.273, 4.678], [-31.916, 4.49], [-31.556, 4.318], [-31.618, 3.839], [-31.672, 3.359], [-32.063, 3.279], [-32.454, 3.182], [-32.847, 3.07], [-33.24, 2.944], [-33.633, 2.804], [-33.661, 2.445], [-33.685, 2.085], [-33.316, 1.89], [-32.946, 1.708], [-32.574, 1.541], [-32.2, 1.389], [-31.825, 1.253], [-31.841, 0.77], [-31.849, 0.286], [-32.23, 0.169], [-32.61, 0.035], [-32.99, -0.115], [-33.369, -0.278], [-33.747, -0.456], [-33.74, -0.816], [-33.73, -1.175], [-33.343, -1.334], [-32.957, -1.479], [-32.57, -1.61], [-32.184, -1.726], [-31.798, -1.825], [-31.766, -2.307], [-31.728, -2.789], [-32.095, -2.943], [-32.461, -3.113], [-32.825, -3.298], [-33.186, -3.498], [-33.545, -3.71], [-33.504, -4.068], [-33.459, -4.425], [-33.059, -4.546], [-32.66, -4.653], [-32.263, -4.746], [-31.867, -4.824], [-31.473, -4.885], [-31.395, -5.362], [-31.31, -5.838], [-31.662, -6.027], [-32.009, -6.231], [-32.353, -6.451], [-32.694, -6.684], [-33.031, -6.931], [-32.955, -7.283], [-32.875, -7.634], [-32.466, -7.715], [-32.059, -7.784], [-31.654, -7.838], [-31.253, -7.877], [-30.855, -7.9], [-30.731, -8.367], [-30.601, -8.832], [-30.932, -9.054], [-31.258, -9.292], [-31.579, -9.543], [-31.896, -9.808], [-32.208, -10.086], [-32.098, -10.429], [-31.985, -10.771], [-31.57, -10.813], [-31.158, -10.841], [-30.75, -10.856], [-30.346, -10.856], [-29.948, -10.841], [-29.78, -11.294], [-29.605, -11.745], [-29.914, -11.997], [-30.216, -12.265], [-30.511, -12.546], [-30.8, -12.841], [-31.084, -13.148], [-30.942, -13.479], [-30.796, -13.808], [-30.379, -13.809], [-29.966, -13.798], [-29.559, -13.773], [-29.157, -13.735], [-28.762, -13.681], [-28.551, -14.116], [-28.334, -14.547], [-28.616, -14.829], [-28.891, -15.124], [-29.158, -15.433], [-29.417, -15.754], [-29.67, -16.086], [-29.496, -16.402], [-29.32, -16.716], [-28.904, -16.677], [-28.494, -16.626], [-28.091, -16.562], [-27.695, -16.485], [-27.307, -16.393], [-27.056, -16.805], [-26.797, -17.214], [-27.052, -17.521], [-27.296, -17.842], [-27.532, -18.175], [-27.759, -18.519], [-27.979, -18.875], [-27.776, -19.172], [-27.57, -19.467], [-27.16, -19.389], [-26.757, -19.298], [-26.362, -19.196], [-25.975, -19.081], [-25.598, -18.952], [-25.307, -19.338], [-25.011, -19.72], [-25.234, -20.05], [-25.447, -20.393], [-25.649, -20.747], [-25.843, -21.112], [-26.026, -21.487], [-25.796, -21.763], [-25.562, -22.037], [-25.162, -21.919], [-24.769, -21.79], [-24.386, -21.65], [-24.012, -21.498], [-23.649, -21.334], [-23.323, -21.69], [-22.991, -22.042], [-23.181, -22.392], [-23.36, -22.754], [-23.527, -23.126], [-23.684, -23.508], [-23.831, -23.899], [-23.575, -24.151], [-23.316, -24.402], [-22.928, -24.245], [-22.551, -24.079], [-22.183, -23.903], [-21.825, -23.716], [-21.48, -23.517], [-21.12, -23.84], [-20.756, -24.158], [-20.912, -24.525], [-21.055, -24.902], [-21.186, -25.289], [-21.305, -25.684], [-21.413, -26.087], [-21.134, -26.314], [-20.852, -26.538], [-20.481, -26.345], [-20.121, -26.143], [-19.772, -25.932], [-19.434, -25.711], [-19.11, -25.48], [-18.721, -25.767], [-18.328, -26.048], [-18.447, -26.429], [-18.553, -26.818], [-18.646, -27.215], [-18.727, -27.62], [-18.796, -28.032], [-18.495, -28.231], [-18.193, -28.427], [-17.843, -28.199], [-17.504, -27.963], [-17.177, -27.719], [-16.862, -27.467], [-16.561, -27.206], [-16.147, -27.454], [-15.728, -27.696], [-15.81, -28.086], [-15.878, -28.483], [-15.932, -28.888], [-15.973, -29.299], [-16.002, -29.715], [-15.684, -29.884], [-15.365, -30.05], [-15.038, -29.789], [-14.724, -29.522], [-14.421, -29.248], [-14.133, -28.966], [-13.858, -28.677], [-13.422, -28.884], [-12.982, -29.084], [-13.026, -29.48], [-13.055, -29.883], [-13.07, -30.291], [-13.071, -30.703], [-13.06, -31.121], [-12.727, -31.258], [-12.393, -31.392], [-12.093, -31.102], [-11.806, -30.805], [-11.531, -30.503], [-11.271, -30.195], [-11.026, -29.881], [-10.571, -30.044], [-10.114, -30.201], [-10.12, -30.6], [-10.11, -31.003], [-10.085, -31.411], [-10.047, -31.822], [-9.995, -32.236], [-9.651, -32.341], [-9.305, -32.442], [-9.035, -32.124], [-8.777, -31.801], [-8.534, -31.474], [-8.304, -31.142], [-8.091, -30.805], [-7.622, -30.924], [-7.152, -31.037], [-7.119, -31.434], [-7.071, -31.834], [-7.007, -32.237], [-6.929, -32.643], [-6.837, -33.05], [-6.484, -33.121], [-6.13, -33.188], [-5.892, -32.846], [-5.667, -32.5], [-5.456, -32.15], [-5.26, -31.798], [-5.08, -31.442], [-4.602, -31.516], [-4.123, -31.582], [-4.052, -31.974], [-3.965, -32.368], [-3.863, -32.763], [-3.746, -33.159], [-3.616, -33.556], [-3.257, -33.592], [-2.899, -33.625], [-2.695, -33.261], [-2.504, -32.895], [-2.328, -32.527], [-2.166, -32.157], [-2.021, -31.786], [-1.539, -31.813]], 8.1);
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkQVRHohlrad_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "pkQVRHohlrad_a2";
    fCylinder(context, A2 + "s0", { "bottomCenter" : vector(60, 1.5, 62) * millimeter, "topCenter" : vector(60, -8.41, 62) * millimeter, "radius" : 37.6 * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "pkQVRHohlrad_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 3";
    const C3 = id + "pkQVRHohlrad_c3";
    fCylinder(context, C3 + "o0", { "bottomCenter" : vector(60, 2.5, 62) * millimeter, "topCenter" : vector(60, -8.42, 62) * millimeter, "radius" : 34.4 * millimeter });
    prog[] = "Abziehen Stufe 3";
    cutAll(context, id + "pkQVRHohlrad_x3", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), qCreatedBy(C3, EntityType.BODY));
    prog[] = "Körper Stufe 4";
    const A4 = id + "pkQVRHohlrad_a4";
    fCylinder(context, A4 + "s0", { "bottomCenter" : vector(60, -8.39, 62) * millimeter, "topCenter" : vector(60, -16.5, 62) * millimeter, "radius" : 15 * millimeter });
    fCylinder(context, A4 + "s1", { "bottomCenter" : vector(60, 0.4, 62) * millimeter, "topCenter" : vector(60, -8.4, 62) * millimeter, "radius" : 12 * millimeter });
    prog[] = "Vereinigen Stufe 4";
    unionAll(context, id + "pkQVRHohlrad_u4", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 5";
    const C5 = id + "pkQVRHohlrad_c5";
    pgOp(context, C5 + "o0", vector(60, -10.8, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[8.75, 6.911], [8.206, 7.549], [7.616, 8.144], [6.983, 8.693], [6.31, 9.193], [5.601, 9.641], [4.861, 10.034], [4.094, 10.371], [3.303, 10.649], [2.494, 10.867], [1.671, 11.024], [0.838, 11.118], [0, 11.15], [-0.838, 11.118], [-1.671, 11.024], [-2.494, 10.867], [-3.303, 10.649], [-4.094, 10.371], [-4.861, 10.034], [-5.601, 9.641], [-6.31, 9.193], [-6.983, 8.693], [-7.616, 8.144], [-8.206, 7.549], [-8.75, 6.911], [-8.75, -6.911], [-8.206, -7.549], [-7.616, -8.144], [-6.983, -8.693], [-6.31, -9.193], [-5.601, -9.641], [-4.861, -10.034], [-4.094, -10.371], [-3.303, -10.649], [-2.494, -10.867], [-1.671, -11.024], [-0.838, -11.118], [0, -11.15], [0.838, -11.118], [1.671, -11.024], [2.494, -10.867], [3.303, -10.649], [4.094, -10.371], [4.861, -10.034], [5.601, -9.641], [6.31, -9.193], [6.983, -8.693], [7.616, -8.144], [8.206, -7.549], [8.75, -6.911]], 8.7);
    coneOp(context, C5 + "o1", vector(60, -6.5, 62) * millimeter, vector(60, -10.81, 62) * millimeter, 7.15, 11.45);
    fCylinder(context, C5 + "o2", { "bottomCenter" : vector(60, 1.4, 62) * millimeter, "topCenter" : vector(60, -7.5, 62) * millimeter, "radius" : 7.25 * millimeter });
    coneOp(context, C5 + "o3", vector(60, -18.7, 62) * millimeter, vector(60, -19.41, 62) * millimeter, 10.95, 11.66);
    fCylinder(context, C5 + "o4", { "bottomCenter" : vector(60, -3, 68.5) * millimeter, "topCenter" : vector(60, -3, 75) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C5 + "o5", { "bottomCenter" : vector(90.012, -0.7, 67.937) * millimeter, "topCenter" : vector(99.251, -0.7, 71.764) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o6", { "bottomCenter" : vector(90.012, 1.3, 67.937) * millimeter, "topCenter" : vector(99.251, 1.3, 71.764) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o7", { "bottomCenter" : vector(90.012, 3.3, 67.937) * millimeter, "topCenter" : vector(99.251, 3.3, 71.764) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o8", { "bottomCenter" : vector(85.42, -0.7, 79.024) * millimeter, "topCenter" : vector(94.659, -0.7, 82.851) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o9", { "bottomCenter" : vector(85.42, 1.3, 79.024) * millimeter, "topCenter" : vector(94.659, 1.3, 82.851) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o10", { "bottomCenter" : vector(85.42, 3.3, 79.024) * millimeter, "topCenter" : vector(94.659, 3.3, 82.851) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o11", { "bottomCenter" : vector(77.024, -0.7, 87.42) * millimeter, "topCenter" : vector(80.851, -0.7, 96.659) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o12", { "bottomCenter" : vector(77.024, 1.3, 87.42) * millimeter, "topCenter" : vector(80.851, 1.3, 96.659) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o13", { "bottomCenter" : vector(77.024, 3.3, 87.42) * millimeter, "topCenter" : vector(80.851, 3.3, 96.659) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o14", { "bottomCenter" : vector(65.937, -0.7, 92.012) * millimeter, "topCenter" : vector(69.764, -0.7, 101.251) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o15", { "bottomCenter" : vector(65.937, 1.3, 92.012) * millimeter, "topCenter" : vector(69.764, 1.3, 101.251) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o16", { "bottomCenter" : vector(65.937, 3.3, 92.012) * millimeter, "topCenter" : vector(69.764, 3.3, 101.251) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o17", { "bottomCenter" : vector(54.063, -0.7, 92.012) * millimeter, "topCenter" : vector(50.236, -0.7, 101.251) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o18", { "bottomCenter" : vector(54.063, 1.3, 92.012) * millimeter, "topCenter" : vector(50.236, 1.3, 101.251) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o19", { "bottomCenter" : vector(54.063, 3.3, 92.012) * millimeter, "topCenter" : vector(50.236, 3.3, 101.251) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o20", { "bottomCenter" : vector(42.976, -0.7, 87.42) * millimeter, "topCenter" : vector(39.149, -0.7, 96.659) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o21", { "bottomCenter" : vector(42.976, 1.3, 87.42) * millimeter, "topCenter" : vector(39.149, 1.3, 96.659) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o22", { "bottomCenter" : vector(42.976, 3.3, 87.42) * millimeter, "topCenter" : vector(39.149, 3.3, 96.659) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o23", { "bottomCenter" : vector(34.58, -0.7, 79.024) * millimeter, "topCenter" : vector(25.341, -0.7, 82.851) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o24", { "bottomCenter" : vector(34.58, 1.3, 79.024) * millimeter, "topCenter" : vector(25.341, 1.3, 82.851) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o25", { "bottomCenter" : vector(34.58, 3.3, 79.024) * millimeter, "topCenter" : vector(25.341, 3.3, 82.851) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o26", { "bottomCenter" : vector(29.988, -0.7, 67.937) * millimeter, "topCenter" : vector(20.749, -0.7, 71.764) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o27", { "bottomCenter" : vector(29.988, 1.3, 67.937) * millimeter, "topCenter" : vector(20.749, 1.3, 71.764) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o28", { "bottomCenter" : vector(29.988, 3.3, 67.937) * millimeter, "topCenter" : vector(20.749, 3.3, 71.764) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o29", { "bottomCenter" : vector(29.988, -0.7, 56.063) * millimeter, "topCenter" : vector(20.749, -0.7, 52.236) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o30", { "bottomCenter" : vector(29.988, 1.3, 56.063) * millimeter, "topCenter" : vector(20.749, 1.3, 52.236) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o31", { "bottomCenter" : vector(29.988, 3.3, 56.063) * millimeter, "topCenter" : vector(20.749, 3.3, 52.236) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o32", { "bottomCenter" : vector(34.58, -0.7, 44.976) * millimeter, "topCenter" : vector(25.341, -0.7, 41.149) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o33", { "bottomCenter" : vector(34.58, 1.3, 44.976) * millimeter, "topCenter" : vector(25.341, 1.3, 41.149) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o34", { "bottomCenter" : vector(34.58, 3.3, 44.976) * millimeter, "topCenter" : vector(25.341, 3.3, 41.149) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o35", { "bottomCenter" : vector(42.976, -0.7, 36.58) * millimeter, "topCenter" : vector(39.149, -0.7, 27.341) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o36", { "bottomCenter" : vector(42.976, 1.3, 36.58) * millimeter, "topCenter" : vector(39.149, 1.3, 27.341) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o37", { "bottomCenter" : vector(42.976, 3.3, 36.58) * millimeter, "topCenter" : vector(39.149, 3.3, 27.341) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o38", { "bottomCenter" : vector(54.063, -0.7, 31.988) * millimeter, "topCenter" : vector(50.236, -0.7, 22.749) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o39", { "bottomCenter" : vector(54.063, 1.3, 31.988) * millimeter, "topCenter" : vector(50.236, 1.3, 22.749) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o40", { "bottomCenter" : vector(54.063, 3.3, 31.988) * millimeter, "topCenter" : vector(50.236, 3.3, 22.749) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o41", { "bottomCenter" : vector(65.937, -0.7, 31.988) * millimeter, "topCenter" : vector(69.764, -0.7, 22.749) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o42", { "bottomCenter" : vector(65.937, 1.3, 31.988) * millimeter, "topCenter" : vector(69.764, 1.3, 22.749) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o43", { "bottomCenter" : vector(65.937, 3.3, 31.988) * millimeter, "topCenter" : vector(69.764, 3.3, 22.749) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o44", { "bottomCenter" : vector(77.024, -0.7, 36.58) * millimeter, "topCenter" : vector(80.851, -0.7, 27.341) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o45", { "bottomCenter" : vector(77.024, 1.3, 36.58) * millimeter, "topCenter" : vector(80.851, 1.3, 27.341) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o46", { "bottomCenter" : vector(77.024, 3.3, 36.58) * millimeter, "topCenter" : vector(80.851, 3.3, 27.341) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o47", { "bottomCenter" : vector(85.42, -0.7, 44.976) * millimeter, "topCenter" : vector(94.659, -0.7, 41.149) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o48", { "bottomCenter" : vector(85.42, 1.3, 44.976) * millimeter, "topCenter" : vector(94.659, 1.3, 41.149) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o49", { "bottomCenter" : vector(85.42, 3.3, 44.976) * millimeter, "topCenter" : vector(94.659, 3.3, 41.149) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o50", { "bottomCenter" : vector(90.012, -0.7, 56.063) * millimeter, "topCenter" : vector(99.251, -0.7, 52.236) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o51", { "bottomCenter" : vector(90.012, 1.3, 56.063) * millimeter, "topCenter" : vector(99.251, 1.3, 52.236) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o52", { "bottomCenter" : vector(90.012, 3.3, 56.063) * millimeter, "topCenter" : vector(99.251, 3.3, 52.236) * millimeter, "radius" : 3.1 * millimeter });
    fCylinder(context, C5 + "o53", { "bottomCenter" : vector(60, -3, 95.4) * millimeter, "topCenter" : vector(60, -3, 100.6) * millimeter, "radius" : 3.1 * millimeter });
    prog[] = "Abziehen Stufe 5";
    cutAll(context, id + "pkQVRHohlrad_x5", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]), qCreatedBy(C5, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]), "QV R: QV-Getriebe Hohlrad 65 Zaehne innen, Modul 1 (radial M3x8, Kragen mit Steckloechern)", color(0.93, 0.55, 0.2));
}

function pk_pkQVRRitzel(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkQVRRitzel_a0";
    pgOp(context, A0 + "s0", vector(60, 3.5, 36) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-0.65, -5.21], [-0.757, -6.061], [-0.738, -6.324], [-0.673, -6.59], [-0.576, -6.859], [-0.45, -7.127], [-0.297, -7.394], [0, -7.4], [0.297, -7.394], [0.45, -7.127], [0.576, -6.859], [0.673, -6.59], [0.738, -6.324], [0.757, -6.061], [0.65, -5.21], [1.256, -5.097], [1.845, -4.915], [2.147, -5.718], [2.285, -5.942], [2.466, -6.149], [2.677, -6.341], [2.914, -6.52], [3.173, -6.685], [3.439, -6.552], [3.699, -6.409], [3.711, -6.102], [3.698, -5.806], [3.659, -5.523], [3.592, -5.256], [3.487, -5.015], [2.997, -4.311], [3.481, -3.93], [3.918, -3.495], [4.558, -4.066], [4.785, -4.199], [5.041, -4.298], [5.318, -4.371], [5.61, -4.419], [5.917, -4.445], [6.09, -4.204], [6.254, -3.956], [6.121, -3.679], [5.972, -3.422], [5.806, -3.19], [5.623, -2.985], [5.418, -2.82], [4.657, -2.424], [4.909, -1.862], [5.093, -1.274], [5.926, -1.482], [6.189, -1.495], [6.461, -1.463], [6.74, -1.399], [7.021, -1.306], [7.304, -1.186], [7.346, -0.892], [7.376, -0.597], [7.13, -0.412], [6.878, -0.255], [6.624, -0.126], [6.366, -0.03], [6.108, 0.021], [5.25, 0.018], [5.212, 0.633], [5.102, 1.239], [5.935, 1.442], [6.174, 1.552], [6.401, 1.707], [6.618, 1.893], [6.824, 2.107], [7.019, 2.345], [6.919, 2.624], [6.808, 2.9], [6.505, 2.948], [6.209, 2.971], [5.923, 2.967], [5.651, 2.932], [5.399, 2.857], [4.64, 2.455], [4.321, 2.982], [3.941, 3.468], [4.585, 4.035], [4.745, 4.244], [4.874, 4.487], [4.98, 4.752], [5.063, 5.037], [5.125, 5.338], [4.907, 5.539], [4.681, 5.731], [4.389, 5.633], [4.117, 5.516], [3.866, 5.38], [3.641, 5.222], [3.453, 5.038], [2.968, 4.331], [2.44, 4.649], [1.878, 4.902], [2.185, 5.704], [2.23, 5.963], [2.231, 6.238], [2.201, 6.522], [2.143, 6.813], [2.058, 7.108], [1.771, 7.185], [1.481, 7.25], [1.269, 7.028], [1.082, 6.798], [0.923, 6.56], [0.797, 6.316], [0.716, 6.066], [0.615, 5.214], [0, 5.25], [-0.615, 5.214], [-0.716, 6.066], [-0.797, 6.316], [-0.923, 6.56], [-1.082, 6.798], [-1.269, 7.028], [-1.481, 7.25], [-1.771, 7.185], [-2.058, 7.108], [-2.143, 6.813], [-2.201, 6.522], [-2.231, 6.238], [-2.23, 5.963], [-2.185, 5.704], [-1.878, 4.902], [-2.44, 4.649], [-2.968, 4.331], [-3.453, 5.038], [-3.641, 5.222], [-3.866, 5.38], [-4.117, 5.516], [-4.389, 5.633], [-4.681, 5.731], [-4.907, 5.539], [-5.125, 5.338], [-5.063, 5.037], [-4.98, 4.752], [-4.874, 4.487], [-4.745, 4.244], [-4.585, 4.035], [-3.941, 3.468], [-4.321, 2.982], [-4.64, 2.455], [-5.399, 2.857], [-5.651, 2.932], [-5.923, 2.967], [-6.209, 2.971], [-6.505, 2.948], [-6.808, 2.9], [-6.919, 2.624], [-7.019, 2.345], [-6.824, 2.107], [-6.618, 1.893], [-6.401, 1.707], [-6.174, 1.552], [-5.935, 1.442], [-5.102, 1.239], [-5.212, 0.633], [-5.25, 0.018], [-6.108, 0.021], [-6.366, -0.03], [-6.624, -0.126], [-6.878, -0.255], [-7.13, -0.412], [-7.376, -0.597], [-7.346, -0.892], [-7.304, -1.186], [-7.021, -1.306], [-6.74, -1.399], [-6.461, -1.463], [-6.189, -1.495], [-5.926, -1.482], [-5.093, -1.274], [-4.909, -1.862], [-4.657, -2.424], [-5.418, -2.82], [-5.623, -2.985], [-5.806, -3.19], [-5.972, -3.422], [-6.121, -3.679], [-6.254, -3.956], [-6.09, -4.204], [-5.917, -4.445], [-5.61, -4.419], [-5.318, -4.371], [-5.041, -4.298], [-4.785, -4.199], [-4.558, -4.066], [-3.918, -3.495], [-3.481, -3.93], [-2.997, -4.311], [-3.487, -5.015], [-3.592, -5.256], [-3.659, -5.523], [-3.698, -5.806], [-3.711, -6.102], [-3.699, -6.409], [-3.439, -6.552], [-3.173, -6.685], [-2.914, -6.52], [-2.677, -6.341], [-2.466, -6.149], [-2.285, -5.942], [-2.147, -5.718], [-1.845, -4.915], [-1.256, -5.097]], 19.3);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkQVRRitzel_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkQVRRitzel_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(58.05, -5.9, 36) * millimeter, "topCenter" : vector(51.3, -5.9, 36) * millimeter, "radius" : 2.1 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(52.9, -5.9, 36) * millimeter, "topCenter" : vector(51.3, -5.9, 36) * millimeter, "radius" : 2.5 * millimeter });
    pgOp(context, C1 + "o2", vector(60, -3.99, 36) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-2.25, -1.581], [-2.071, -1.809], [-1.869, -2.017], [-1.647, -2.202], [-1.406, -2.363], [-1.15, -2.498], [-0.881, -2.605], [-0.602, -2.683], [-0.316, -2.732], [-0.027, -2.75], [0.262, -2.737], [0.549, -2.695], [0.829, -2.622], [1.1, -2.52], [1.359, -2.39], [1.603, -2.234], [1.829, -2.053], [2.035, -1.849], [2.218, -1.625], [2.377, -1.383], [2.509, -1.125], [2.614, -0.855], [2.689, -0.575], [2.735, -0.289], [2.75, 0], [2.735, 0.289], [2.689, 0.575], [2.614, 0.855], [2.509, 1.125], [2.377, 1.383], [2.218, 1.625], [2.035, 1.849], [1.829, 2.053], [1.603, 2.234], [1.359, 2.39], [1.1, 2.52], [0.829, 2.622], [0.549, 2.695], [0.262, 2.737], [-0.027, 2.75], [-0.316, 2.732], [-0.602, 2.683], [-0.881, 2.605], [-1.15, 2.498], [-1.406, 2.363], [-1.647, 2.202], [-1.869, 2.017], [-2.071, 1.809], [-2.25, 1.581]], 12.81);
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(60, 4.5, 36) * millimeter, "topCenter" : vector(60, -4, 36) * millimeter, "radius" : 2.9 * millimeter });
    coneOp(context, C1 + "o4", vector(60, 3.51, 36) * millimeter, vector(60, 2.9, 36) * millimeter, 3.5, 2.9);
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkQVRRitzel_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "pkQVRRitzel_a2";
    fCuboid(context, A2 + "s0", { "corner1" : vector(56.95, -5.2, 32.95) * millimeter, "corner2" : vector(58.2, -5, 39.05) * millimeter });
    fCuboid(context, A2 + "s1", { "corner1" : vector(56.95, -10.5, 32.95) * millimeter, "corner2" : vector(58.2, -10.3, 39.05) * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "pkQVRRitzel_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), "QV R: QV-Getriebe Ritzel 13 Zaehne, Modul 1 (NEMA-Welle, 2 Quetschstege, M5-Madenschraube, v2 Zaehne durchgehend, langer Schaft)", color(0.93, 0.55, 0.2));
}

function pk_pkQVRGetriebeplatte(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkQVRGetriebeplatte_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(15, 4, 13.5) * millimeter, "corner2" : vector(105, 8, 82) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(60, 4.01, 62) * millimeter, "topCenter" : vector(60, 1, 62) * millimeter, "radius" : 11 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(20, 4.01, 47) * millimeter, "topCenter" : vector(20, -20, 47) * millimeter, "radius" : 4.5 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(20, 4.01, 77) * millimeter, "topCenter" : vector(20, -20, 77) * millimeter, "radius" : 4.5 * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(100, 4.01, 47) * millimeter, "topCenter" : vector(100, -20, 47) * millimeter, "radius" : 4.5 * millimeter });
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(100, 4.01, 77) * millimeter, "topCenter" : vector(100, -20, 77) * millimeter, "radius" : 4.5 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkQVRGetriebeplatte_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkQVRGetriebeplatte_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(60, 9, 62) * millimeter, "topCenter" : vector(60, 0, 62) * millimeter, "radius" : 7.25 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(60, 9, 36) * millimeter, "topCenter" : vector(60, 3, 36) * millimeter, "radius" : 11.2 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(44.5, 9, 20.5) * millimeter, "topCenter" : vector(44.5, 3, 20.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(20, -6, 47) * millimeter, "topCenter" : vector(20, -21, 47) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(44.5, 9, 51.5) * millimeter, "topCenter" : vector(44.5, 3, 51.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o5", { "bottomCenter" : vector(20, -6, 77) * millimeter, "topCenter" : vector(20, -21, 77) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o6", { "bottomCenter" : vector(75.5, 9, 20.5) * millimeter, "topCenter" : vector(75.5, 3, 20.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o7", { "bottomCenter" : vector(100, -6, 47) * millimeter, "topCenter" : vector(100, -21, 47) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o8", { "bottomCenter" : vector(75.5, 9, 51.5) * millimeter, "topCenter" : vector(75.5, 3, 51.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o9", { "bottomCenter" : vector(100, -6, 77) * millimeter, "topCenter" : vector(100, -21, 77) * millimeter, "radius" : 1.3 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkQVRGetriebeplatte_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV R: QV-Getriebe Getriebeplatte (Motor, Wellenlager, 4 Pfosten an den Rahmen)", color(0.93, 0.55, 0.2));
}

function pk_pkQVRL6203H(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkQVRL6203H_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(63.5, -29, 62) * millimeter, "topCenter" : vector(63.5, -41, 62) * millimeter, "radius" : 20 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkQVRL6203H_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkQVRL6203H_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(63.5, -28, 62) * millimeter, "topCenter" : vector(63.5, -42, 62) * millimeter, "radius" : 8.5 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkQVRL6203H_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV R: Lager 6203 hinten (Dummy)", color(0.65, 0.67, 0.7));
}

function pk_pkQVRL6203V(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkQVRL6203V_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(63.5, -41, 62) * millimeter, "topCenter" : vector(63.5, -53, 62) * millimeter, "radius" : 20 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkQVRL6203V_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkQVRL6203V_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(63.5, -40, 62) * millimeter, "topCenter" : vector(63.5, -54, 62) * millimeter, "radius" : 8.5 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkQVRL6203V_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV R: Lager 6203 vorn (Dummy)", color(0.65, 0.67, 0.7));
}

function pk_pkQVRL6200(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkQVRL6200_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(60, -58.2, 62) * millimeter, "topCenter" : vector(60, -67.2, 62) * millimeter, "radius" : 15 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkQVRL6200_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkQVRL6200_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(60, -57.2, 62) * millimeter, "topCenter" : vector(60, -68.2, 62) * millimeter, "radius" : 5 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkQVRL6200_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV R: Lager 6200 (Dummy)", color(0.65, 0.67, 0.7));
}

function pk_pkQVRM8(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkQVRM8_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(60, -8, 62) * millimeter, "topCenter" : vector(60, -67.26, 62) * millimeter, "radius" : 4 * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(60, 2.75, 62) * millimeter, "topCenter" : vector(60, -8.01, 62) * millimeter, "radius" : 3.5 * millimeter });
    pgOp(context, A0 + "s2", vector(60, -67.25, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[7.5, 0], [3.75, 6.495], [-3.75, 6.495], [-7.5, 0], [-3.75, -6.495], [3.75, -6.495]], 5.3);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkQVRM8_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV R: M8 x 70 DIN 933 (Stahlkern, Dummy)", color(0.65, 0.67, 0.7));
}

function pk_pkQVRNema(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkQVRNema_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(38.85, 8, 14.85) * millimeter, "corner2" : vector(81.15, 48, 57.15) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(52, 36, 4.85) * millimeter, "corner2" : vector(68, 48, 14.95) * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(60, 8.1, 36) * millimeter, "topCenter" : vector(60, 6, 36) * millimeter, "radius" : 11 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(60, 8, 36) * millimeter, "topCenter" : vector(60, -16, 36) * millimeter, "radius" : 2.5 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkQVRNema_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV R: NEMA 17 (Dummy, mit Stecker und Kabelbogen nach unten)", color(0.3, 0.3, 0.32));
}

function pk_pkRiegelUR(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkRiegelUR_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(10, -20, 2.4) * millimeter, "corner2" : vector(110, -14, 40) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(10, -62, 2.4) * millimeter, "corner2" : vector(110, -19.99, 7.4) * millimeter });
    pgOp(context, A0 + "s2", vector(10, 0, 0) * millimeter, vector(0, 1, 0), vector(0, 0, 1), [[-14.01, 2.4], [16, 2.4], [-14.01, 38]], 4.5);
    pgOp(context, A0 + "s3", vector(105.5, 0, 0) * millimeter, vector(0, 1, 0), vector(0, 0, 1), [[-14.01, 2.4], [16, 2.4], [-14.01, 38]], 4.5);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkRiegelUR_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkRiegelUR_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(60, -21, 62) * millimeter, "topCenter" : vector(60, -13, 62) * millimeter, "radius" : 37.5 * millimeter });
    pgOp(context, C1 + "o1", vector(0, -13, 0) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[105.5, 77], [105.394, 78.073], [105.081, 79.105], [104.573, 80.056], [103.889, 80.889], [103.056, 81.573], [102.105, 82.081], [101.073, 82.394], [100, 82.5], [20, 82.5], [18.927, 82.394], [17.895, 82.081], [16.944, 81.573], [16.111, 80.889], [15.427, 80.056], [14.919, 79.105], [14.606, 78.073], [14.5, 77], [14.5, 47], [14.606, 45.927], [14.919, 44.895], [15.427, 43.944], [16.111, 43.111], [16.944, 42.427], [17.895, 41.919], [18.927, 41.606], [20, 41.5], [100, 41.5], [101.073, 41.606], [102.105, 41.919], [103.056, 42.427], [103.889, 43.111], [104.573, 43.944], [105.081, 44.895], [105.394, 45.927], [105.5, 47]], 8);
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(34, -21, 28.5) * millimeter, "topCenter" : vector(34, -13, 28.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(86, -21, 28.5) * millimeter, "topCenter" : vector(86, -13, 28.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(25, -25, 1.4) * millimeter, "topCenter" : vector(25, -25, 8.4) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o5", { "bottomCenter" : vector(25, -45, 1.4) * millimeter, "topCenter" : vector(25, -45, 8.4) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o6", { "bottomCenter" : vector(45, -25, 1.4) * millimeter, "topCenter" : vector(45, -25, 8.4) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o7", { "bottomCenter" : vector(45, -45, 1.4) * millimeter, "topCenter" : vector(45, -45, 8.4) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o8", { "bottomCenter" : vector(75, -25, 1.4) * millimeter, "topCenter" : vector(75, -25, 8.4) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o9", { "bottomCenter" : vector(75, -45, 1.4) * millimeter, "topCenter" : vector(75, -45, 8.4) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o10", { "bottomCenter" : vector(95, -25, 1.4) * millimeter, "topCenter" : vector(95, -25, 8.4) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o11", { "bottomCenter" : vector(95, -45, 1.4) * millimeter, "topCenter" : vector(95, -45, 8.4) * millimeter, "radius" : 1.3 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkRiegelUR_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Riegel unten R (mit Fuß)", color(0.78, 0.8, 0.82));
}

function pk_pkRiegelOR(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkRiegelOR_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(10, -20, 84) * millimeter, "corner2" : vector(110, -14, 106) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(10, -14.01, 100) * millimeter, "corner2" : vector(110, -6, 106) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkRiegelOR_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkRiegelOR_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(60, -21, 62) * millimeter, "topCenter" : vector(60, -13, 62) * millimeter, "radius" : 37.5 * millimeter });
    pgOp(context, C1 + "o1", vector(0, -13, 0) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[105.5, 77], [105.394, 78.073], [105.081, 79.105], [104.573, 80.056], [103.889, 80.889], [103.056, 81.573], [102.105, 82.081], [101.073, 82.394], [100, 82.5], [20, 82.5], [18.927, 82.394], [17.895, 82.081], [16.944, 81.573], [16.111, 80.889], [15.427, 80.056], [14.919, 79.105], [14.606, 78.073], [14.5, 77], [14.5, 47], [14.606, 45.927], [14.919, 44.895], [15.427, 43.944], [16.111, 43.111], [16.944, 42.427], [17.895, 41.919], [18.927, 41.606], [20, 41.5], [100, 41.5], [101.073, 41.606], [102.105, 41.919], [103.056, 42.427], [103.889, 43.111], [104.573, 43.944], [105.081, 44.895], [105.394, 45.927], [105.5, 47]], 8);
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(34, -21, 95.5) * millimeter, "topCenter" : vector(34, -13, 95.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(86, -21, 95.5) * millimeter, "topCenter" : vector(86, -13, 95.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(25, -15, 97) * millimeter, "topCenter" : vector(25, -15, 107) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o5", { "bottomCenter" : vector(95, -15, 97) * millimeter, "topCenter" : vector(95, -15, 107) * millimeter, "radius" : 1.3 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkRiegelOR_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Riegel oben R (trägt den Zwischenboden mit)", color(0.78, 0.8, 0.82));
}

function pk_pkKonsole1(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkKonsole1_a0";
    pgOp(context, A0 + "s0", vector(120.6, -5, 0) * millimeter, vector(-1, 0, 0), vector(0, 0, 1), [[0, 84.5], [0, 106], [14.5, 106], [14.5, 99]], 20);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkKonsole1_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkKonsole1_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(121.1, 5, 100) * millimeter, "topCenter" : vector(113.6, 5, 100) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(110.1, 5, 97) * millimeter, "topCenter" : vector(110.1, 5, 106.5) * millimeter, "radius" : 1.3 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkKonsole1_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Konsole 1 (rechts 5)", color(0.78, 0.8, 0.82));
}

function pk_pkKonsole2(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkKonsole2_a0";
    pgOp(context, A0 + "s0", vector(120.6, 35, 0) * millimeter, vector(-1, 0, 0), vector(0, 0, 1), [[0, 84.5], [0, 106], [14.5, 106], [14.5, 99]], 20);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkKonsole2_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkKonsole2_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(121.1, 45, 100) * millimeter, "topCenter" : vector(113.6, 45, 100) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(110.1, 45, 97) * millimeter, "topCenter" : vector(110.1, 45, 106.5) * millimeter, "radius" : 1.3 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkKonsole2_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Konsole 2 (rechts 45)", color(0.78, 0.8, 0.82));
}

function pk_pkKonsole3(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkKonsole3_a0";
    pgOp(context, A0 + "s0", vector(-120.6, 15, 0) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[0, 84.5], [0, 106], [14.5, 106], [14.5, 99]], 20);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkKonsole3_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkKonsole3_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-121.1, 5, 100) * millimeter, "topCenter" : vector(-113.6, 5, 100) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(-110.1, 5, 97) * millimeter, "topCenter" : vector(-110.1, 5, 106.5) * millimeter, "radius" : 1.3 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkKonsole3_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Konsole 3 (links 5)", color(0.78, 0.8, 0.82));
}

function pk_pkKonsole4(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkKonsole4_a0";
    pgOp(context, A0 + "s0", vector(-120.6, 55, 0) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[0, 84.5], [0, 106], [14.5, 106], [14.5, 99]], 20);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkKonsole4_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkKonsole4_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-121.1, 45, 100) * millimeter, "topCenter" : vector(-113.6, 45, 100) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(-110.1, 45, 97) * millimeter, "topCenter" : vector(-110.1, 45, 106.5) * millimeter, "radius" : 1.3 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkKonsole4_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Konsole 4 (links 45)", color(0.78, 0.8, 0.82));
}

function pk_pkKonsole5(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkKonsole5_a0";
    pgOp(context, A0 + "s0", vector(-5, -80.1, 0) * millimeter, vector(0, 1, 0), vector(0, 0, 1), [[0, 84.5], [0, 106], [14.5, 106], [14.5, 99]], 20);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkKonsole5_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkKonsole5_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(5, -80.6, 100) * millimeter, "topCenter" : vector(5, -73.1, 100) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(5, -69.6, 97) * millimeter, "topCenter" : vector(5, -69.6, 106.5) * millimeter, "radius" : 1.3 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkKonsole5_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Konsole 5 (vorn 5)", color(0.78, 0.8, 0.82));
}

function pk_pkKonsole6(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkKonsole6_a0";
    pgOp(context, A0 + "s0", vector(15, 80.1, 0) * millimeter, vector(0, -1, 0), vector(0, 0, 1), [[0, 84.5], [0, 106], [14.5, 106], [14.5, 99]], 20);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkKonsole6_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkKonsole6_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(5, 80.6, 100) * millimeter, "topCenter" : vector(5, 73.1, 100) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(5, 69.6, 97) * millimeter, "topCenter" : vector(5, 69.6, 106.5) * millimeter, "radius" : 1.3 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkKonsole6_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Konsole 6 (hinten 5)", color(0.78, 0.8, 0.82));
}

function pk_pkZwischenboden(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkZwischenboden_a0";
    pgOp(context, A0 + "s0", vector(0, 0, 106) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[114, 71.5], [113.962, 71.89], [113.848, 72.265], [113.663, 72.611], [113.414, 72.914], [113.111, 73.163], [112.765, 73.348], [112.39, 73.462], [112, 73.5], [-112, 73.5], [-112.39, 73.462], [-112.765, 73.348], [-113.111, 73.163], [-113.414, 72.914], [-113.663, 72.611], [-113.848, 72.265], [-113.962, 71.89], [-114, 71.5], [-114, -71.5], [-113.962, -71.89], [-113.848, -72.265], [-113.663, -72.611], [-113.414, -72.914], [-113.111, -73.163], [-112.765, -73.348], [-112.39, -73.462], [-112, -73.5], [112, -73.5], [112.39, -73.462], [112.765, -73.348], [113.111, -73.163], [113.414, -72.914], [113.663, -72.611], [113.848, -72.265], [113.962, -71.89], [114, -71.5]], 3);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkZwischenboden_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkZwischenboden_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-116.6, -76.1, 105) * millimeter, "topCenter" : vector(-116.6, -76.1, 110) * millimeter, "radius" : 7.2 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(-116.6, 76.1, 105) * millimeter, "topCenter" : vector(-116.6, 76.1, 110) * millimeter, "radius" : 7.2 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(116.6, -76.1, 105) * millimeter, "topCenter" : vector(116.6, -76.1, 110) * millimeter, "radius" : 7.2 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(116.6, 76.1, 105) * millimeter, "topCenter" : vector(116.6, 76.1, 110) * millimeter, "radius" : 7.2 * millimeter });
    pgOp(context, C1 + "o4", vector(0, 0, 105) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[16, -51.5], [15.942, -50.915], [15.772, -50.352], [15.494, -49.833], [15.121, -49.379], [14.667, -49.006], [14.148, -48.728], [13.585, -48.558], [13, -48.5], [-13, -48.5], [-13.585, -48.558], [-14.148, -48.728], [-14.667, -49.006], [-15.121, -49.379], [-15.494, -49.833], [-15.772, -50.352], [-15.942, -50.915], [-16, -51.5], [-16, -62.5], [-15.942, -63.085], [-15.772, -63.648], [-15.494, -64.167], [-15.121, -64.621], [-14.667, -64.994], [-14.148, -65.272], [-13.585, -65.442], [-13, -65.5], [13, -65.5], [13.585, -65.442], [14.148, -65.272], [14.667, -64.994], [15.121, -64.621], [15.494, -64.167], [15.772, -63.648], [15.942, -63.085], [16, -62.5]], 5);
    fCuboid(context, C1 + "o5", { "corner1" : vector(-94, 15, 105) * millimeter, "corner2" : vector(-76, 85.1, 110) * millimeter });
    fCuboid(context, C1 + "o6", { "corner1" : vector(76, 15, 105) * millimeter, "corner2" : vector(94, 85.1, 110) * millimeter });
    fCylinder(context, C1 + "o7", { "bottomCenter" : vector(-105, -65, 105) * millimeter, "topCenter" : vector(-105, -65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o8", { "bottomCenter" : vector(-105, -55, 105) * millimeter, "topCenter" : vector(-105, -55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o9", { "bottomCenter" : vector(-105, -45, 105) * millimeter, "topCenter" : vector(-105, -45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o10", { "bottomCenter" : vector(-105, -35, 105) * millimeter, "topCenter" : vector(-105, -35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o11", { "bottomCenter" : vector(-105, -25, 105) * millimeter, "topCenter" : vector(-105, -25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o12", { "bottomCenter" : vector(-105, -15, 105) * millimeter, "topCenter" : vector(-105, -15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o13", { "bottomCenter" : vector(-105, -5, 105) * millimeter, "topCenter" : vector(-105, -5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o14", { "bottomCenter" : vector(-105, 5, 105) * millimeter, "topCenter" : vector(-105, 5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o15", { "bottomCenter" : vector(-105, 15, 105) * millimeter, "topCenter" : vector(-105, 15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o16", { "bottomCenter" : vector(-105, 25, 105) * millimeter, "topCenter" : vector(-105, 25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o17", { "bottomCenter" : vector(-105, 35, 105) * millimeter, "topCenter" : vector(-105, 35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o18", { "bottomCenter" : vector(-105, 45, 105) * millimeter, "topCenter" : vector(-105, 45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o19", { "bottomCenter" : vector(-105, 55, 105) * millimeter, "topCenter" : vector(-105, 55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o20", { "bottomCenter" : vector(-105, 65, 105) * millimeter, "topCenter" : vector(-105, 65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o21", { "bottomCenter" : vector(-95, -65, 105) * millimeter, "topCenter" : vector(-95, -65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o22", { "bottomCenter" : vector(-95, -55, 105) * millimeter, "topCenter" : vector(-95, -55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o23", { "bottomCenter" : vector(-95, -45, 105) * millimeter, "topCenter" : vector(-95, -45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o24", { "bottomCenter" : vector(-95, -35, 105) * millimeter, "topCenter" : vector(-95, -35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o25", { "bottomCenter" : vector(-95, -25, 105) * millimeter, "topCenter" : vector(-95, -25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o26", { "bottomCenter" : vector(-95, -15, 105) * millimeter, "topCenter" : vector(-95, -15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o27", { "bottomCenter" : vector(-95, -5, 105) * millimeter, "topCenter" : vector(-95, -5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o28", { "bottomCenter" : vector(-95, 5, 105) * millimeter, "topCenter" : vector(-95, 5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o29", { "bottomCenter" : vector(-85, -65, 105) * millimeter, "topCenter" : vector(-85, -65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o30", { "bottomCenter" : vector(-85, -55, 105) * millimeter, "topCenter" : vector(-85, -55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o31", { "bottomCenter" : vector(-85, -45, 105) * millimeter, "topCenter" : vector(-85, -45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o32", { "bottomCenter" : vector(-85, -35, 105) * millimeter, "topCenter" : vector(-85, -35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o33", { "bottomCenter" : vector(-85, -25, 105) * millimeter, "topCenter" : vector(-85, -25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o34", { "bottomCenter" : vector(-85, -15, 105) * millimeter, "topCenter" : vector(-85, -15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o35", { "bottomCenter" : vector(-85, -5, 105) * millimeter, "topCenter" : vector(-85, -5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o36", { "bottomCenter" : vector(-85, 5, 105) * millimeter, "topCenter" : vector(-85, 5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o37", { "bottomCenter" : vector(-75, -65, 105) * millimeter, "topCenter" : vector(-75, -65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o38", { "bottomCenter" : vector(-75, -55, 105) * millimeter, "topCenter" : vector(-75, -55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o39", { "bottomCenter" : vector(-75, -45, 105) * millimeter, "topCenter" : vector(-75, -45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o40", { "bottomCenter" : vector(-75, -35, 105) * millimeter, "topCenter" : vector(-75, -35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o41", { "bottomCenter" : vector(-75, -25, 105) * millimeter, "topCenter" : vector(-75, -25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o42", { "bottomCenter" : vector(-75, -15, 105) * millimeter, "topCenter" : vector(-75, -15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o43", { "bottomCenter" : vector(-75, -5, 105) * millimeter, "topCenter" : vector(-75, -5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o44", { "bottomCenter" : vector(-75, 5, 105) * millimeter, "topCenter" : vector(-75, 5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o45", { "bottomCenter" : vector(-65, -65, 105) * millimeter, "topCenter" : vector(-65, -65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o46", { "bottomCenter" : vector(-65, -55, 105) * millimeter, "topCenter" : vector(-65, -55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o47", { "bottomCenter" : vector(-65, -45, 105) * millimeter, "topCenter" : vector(-65, -45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o48", { "bottomCenter" : vector(-65, -35, 105) * millimeter, "topCenter" : vector(-65, -35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o49", { "bottomCenter" : vector(-65, -25, 105) * millimeter, "topCenter" : vector(-65, -25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o50", { "bottomCenter" : vector(-65, -15, 105) * millimeter, "topCenter" : vector(-65, -15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o51", { "bottomCenter" : vector(-65, -5, 105) * millimeter, "topCenter" : vector(-65, -5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o52", { "bottomCenter" : vector(-65, 5, 105) * millimeter, "topCenter" : vector(-65, 5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o53", { "bottomCenter" : vector(-65, 15, 105) * millimeter, "topCenter" : vector(-65, 15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o54", { "bottomCenter" : vector(-65, 25, 105) * millimeter, "topCenter" : vector(-65, 25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o55", { "bottomCenter" : vector(-65, 35, 105) * millimeter, "topCenter" : vector(-65, 35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o56", { "bottomCenter" : vector(-65, 45, 105) * millimeter, "topCenter" : vector(-65, 45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o57", { "bottomCenter" : vector(-65, 55, 105) * millimeter, "topCenter" : vector(-65, 55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o58", { "bottomCenter" : vector(-65, 65, 105) * millimeter, "topCenter" : vector(-65, 65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o59", { "bottomCenter" : vector(-55, -65, 105) * millimeter, "topCenter" : vector(-55, -65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o60", { "bottomCenter" : vector(-55, -55, 105) * millimeter, "topCenter" : vector(-55, -55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o61", { "bottomCenter" : vector(-55, -45, 105) * millimeter, "topCenter" : vector(-55, -45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o62", { "bottomCenter" : vector(-55, -35, 105) * millimeter, "topCenter" : vector(-55, -35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o63", { "bottomCenter" : vector(-55, -25, 105) * millimeter, "topCenter" : vector(-55, -25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o64", { "bottomCenter" : vector(-55, -15, 105) * millimeter, "topCenter" : vector(-55, -15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o65", { "bottomCenter" : vector(-55, -5, 105) * millimeter, "topCenter" : vector(-55, -5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o66", { "bottomCenter" : vector(-55, 5, 105) * millimeter, "topCenter" : vector(-55, 5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o67", { "bottomCenter" : vector(-55, 15, 105) * millimeter, "topCenter" : vector(-55, 15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o68", { "bottomCenter" : vector(-55, 25, 105) * millimeter, "topCenter" : vector(-55, 25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o69", { "bottomCenter" : vector(-55, 35, 105) * millimeter, "topCenter" : vector(-55, 35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o70", { "bottomCenter" : vector(-55, 45, 105) * millimeter, "topCenter" : vector(-55, 45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o71", { "bottomCenter" : vector(-55, 55, 105) * millimeter, "topCenter" : vector(-55, 55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o72", { "bottomCenter" : vector(-55, 65, 105) * millimeter, "topCenter" : vector(-55, 65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o73", { "bottomCenter" : vector(-45, -65, 105) * millimeter, "topCenter" : vector(-45, -65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o74", { "bottomCenter" : vector(-45, -55, 105) * millimeter, "topCenter" : vector(-45, -55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o75", { "bottomCenter" : vector(-45, -45, 105) * millimeter, "topCenter" : vector(-45, -45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o76", { "bottomCenter" : vector(-45, -35, 105) * millimeter, "topCenter" : vector(-45, -35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o77", { "bottomCenter" : vector(-45, -25, 105) * millimeter, "topCenter" : vector(-45, -25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o78", { "bottomCenter" : vector(-45, -15, 105) * millimeter, "topCenter" : vector(-45, -15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o79", { "bottomCenter" : vector(-45, -5, 105) * millimeter, "topCenter" : vector(-45, -5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o80", { "bottomCenter" : vector(-45, 5, 105) * millimeter, "topCenter" : vector(-45, 5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o81", { "bottomCenter" : vector(-45, 15, 105) * millimeter, "topCenter" : vector(-45, 15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o82", { "bottomCenter" : vector(-45, 25, 105) * millimeter, "topCenter" : vector(-45, 25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o83", { "bottomCenter" : vector(-45, 35, 105) * millimeter, "topCenter" : vector(-45, 35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o84", { "bottomCenter" : vector(-45, 45, 105) * millimeter, "topCenter" : vector(-45, 45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o85", { "bottomCenter" : vector(-45, 55, 105) * millimeter, "topCenter" : vector(-45, 55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o86", { "bottomCenter" : vector(-45, 65, 105) * millimeter, "topCenter" : vector(-45, 65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o87", { "bottomCenter" : vector(-35, -65, 105) * millimeter, "topCenter" : vector(-35, -65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o88", { "bottomCenter" : vector(-35, -55, 105) * millimeter, "topCenter" : vector(-35, -55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o89", { "bottomCenter" : vector(-35, -45, 105) * millimeter, "topCenter" : vector(-35, -45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o90", { "bottomCenter" : vector(-35, -35, 105) * millimeter, "topCenter" : vector(-35, -35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o91", { "bottomCenter" : vector(-35, -25, 105) * millimeter, "topCenter" : vector(-35, -25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o92", { "bottomCenter" : vector(-35, -15, 105) * millimeter, "topCenter" : vector(-35, -15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o93", { "bottomCenter" : vector(-35, -5, 105) * millimeter, "topCenter" : vector(-35, -5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o94", { "bottomCenter" : vector(-35, 5, 105) * millimeter, "topCenter" : vector(-35, 5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o95", { "bottomCenter" : vector(-35, 15, 105) * millimeter, "topCenter" : vector(-35, 15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o96", { "bottomCenter" : vector(-35, 25, 105) * millimeter, "topCenter" : vector(-35, 25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o97", { "bottomCenter" : vector(-35, 35, 105) * millimeter, "topCenter" : vector(-35, 35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o98", { "bottomCenter" : vector(-35, 45, 105) * millimeter, "topCenter" : vector(-35, 45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o99", { "bottomCenter" : vector(-35, 55, 105) * millimeter, "topCenter" : vector(-35, 55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o100", { "bottomCenter" : vector(-35, 65, 105) * millimeter, "topCenter" : vector(-35, 65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o101", { "bottomCenter" : vector(-25, -65, 105) * millimeter, "topCenter" : vector(-25, -65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o102", { "bottomCenter" : vector(-25, -55, 105) * millimeter, "topCenter" : vector(-25, -55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o103", { "bottomCenter" : vector(-25, -45, 105) * millimeter, "topCenter" : vector(-25, -45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o104", { "bottomCenter" : vector(-25, -35, 105) * millimeter, "topCenter" : vector(-25, -35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o105", { "bottomCenter" : vector(-25, -25, 105) * millimeter, "topCenter" : vector(-25, -25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o106", { "bottomCenter" : vector(-25, -15, 105) * millimeter, "topCenter" : vector(-25, -15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o107", { "bottomCenter" : vector(-25, -5, 105) * millimeter, "topCenter" : vector(-25, -5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o108", { "bottomCenter" : vector(-25, 5, 105) * millimeter, "topCenter" : vector(-25, 5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o109", { "bottomCenter" : vector(-25, 15, 105) * millimeter, "topCenter" : vector(-25, 15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o110", { "bottomCenter" : vector(-25, 25, 105) * millimeter, "topCenter" : vector(-25, 25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o111", { "bottomCenter" : vector(-25, 35, 105) * millimeter, "topCenter" : vector(-25, 35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o112", { "bottomCenter" : vector(-25, 45, 105) * millimeter, "topCenter" : vector(-25, 45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o113", { "bottomCenter" : vector(-25, 55, 105) * millimeter, "topCenter" : vector(-25, 55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o114", { "bottomCenter" : vector(-25, 65, 105) * millimeter, "topCenter" : vector(-25, 65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o115", { "bottomCenter" : vector(-15, -45, 105) * millimeter, "topCenter" : vector(-15, -45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o116", { "bottomCenter" : vector(-15, -35, 105) * millimeter, "topCenter" : vector(-15, -35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o117", { "bottomCenter" : vector(-15, -25, 105) * millimeter, "topCenter" : vector(-15, -25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o118", { "bottomCenter" : vector(-15, -15, 105) * millimeter, "topCenter" : vector(-15, -15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o119", { "bottomCenter" : vector(-15, -5, 105) * millimeter, "topCenter" : vector(-15, -5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o120", { "bottomCenter" : vector(-15, 5, 105) * millimeter, "topCenter" : vector(-15, 5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o121", { "bottomCenter" : vector(-15, 15, 105) * millimeter, "topCenter" : vector(-15, 15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o122", { "bottomCenter" : vector(-15, 25, 105) * millimeter, "topCenter" : vector(-15, 25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o123", { "bottomCenter" : vector(-15, 35, 105) * millimeter, "topCenter" : vector(-15, 35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o124", { "bottomCenter" : vector(-15, 45, 105) * millimeter, "topCenter" : vector(-15, 45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o125", { "bottomCenter" : vector(-15, 55, 105) * millimeter, "topCenter" : vector(-15, 55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o126", { "bottomCenter" : vector(-15, 65, 105) * millimeter, "topCenter" : vector(-15, 65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o127", { "bottomCenter" : vector(-5, -45, 105) * millimeter, "topCenter" : vector(-5, -45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o128", { "bottomCenter" : vector(-5, -35, 105) * millimeter, "topCenter" : vector(-5, -35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o129", { "bottomCenter" : vector(-5, -25, 105) * millimeter, "topCenter" : vector(-5, -25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o130", { "bottomCenter" : vector(-5, -15, 105) * millimeter, "topCenter" : vector(-5, -15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o131", { "bottomCenter" : vector(-5, -5, 105) * millimeter, "topCenter" : vector(-5, -5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o132", { "bottomCenter" : vector(-5, 5, 105) * millimeter, "topCenter" : vector(-5, 5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o133", { "bottomCenter" : vector(-5, 15, 105) * millimeter, "topCenter" : vector(-5, 15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o134", { "bottomCenter" : vector(-5, 25, 105) * millimeter, "topCenter" : vector(-5, 25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o135", { "bottomCenter" : vector(-5, 35, 105) * millimeter, "topCenter" : vector(-5, 35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o136", { "bottomCenter" : vector(-5, 45, 105) * millimeter, "topCenter" : vector(-5, 45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o137", { "bottomCenter" : vector(-5, 55, 105) * millimeter, "topCenter" : vector(-5, 55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o138", { "bottomCenter" : vector(-5, 65, 105) * millimeter, "topCenter" : vector(-5, 65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o139", { "bottomCenter" : vector(5, -45, 105) * millimeter, "topCenter" : vector(5, -45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o140", { "bottomCenter" : vector(5, -35, 105) * millimeter, "topCenter" : vector(5, -35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o141", { "bottomCenter" : vector(5, -25, 105) * millimeter, "topCenter" : vector(5, -25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o142", { "bottomCenter" : vector(5, -15, 105) * millimeter, "topCenter" : vector(5, -15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o143", { "bottomCenter" : vector(5, -5, 105) * millimeter, "topCenter" : vector(5, -5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o144", { "bottomCenter" : vector(5, 5, 105) * millimeter, "topCenter" : vector(5, 5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o145", { "bottomCenter" : vector(5, 15, 105) * millimeter, "topCenter" : vector(5, 15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o146", { "bottomCenter" : vector(5, 25, 105) * millimeter, "topCenter" : vector(5, 25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o147", { "bottomCenter" : vector(5, 35, 105) * millimeter, "topCenter" : vector(5, 35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o148", { "bottomCenter" : vector(5, 45, 105) * millimeter, "topCenter" : vector(5, 45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o149", { "bottomCenter" : vector(5, 55, 105) * millimeter, "topCenter" : vector(5, 55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o150", { "bottomCenter" : vector(5, 65, 105) * millimeter, "topCenter" : vector(5, 65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o151", { "bottomCenter" : vector(15, -45, 105) * millimeter, "topCenter" : vector(15, -45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o152", { "bottomCenter" : vector(15, -35, 105) * millimeter, "topCenter" : vector(15, -35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o153", { "bottomCenter" : vector(15, -25, 105) * millimeter, "topCenter" : vector(15, -25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o154", { "bottomCenter" : vector(15, -15, 105) * millimeter, "topCenter" : vector(15, -15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o155", { "bottomCenter" : vector(15, -5, 105) * millimeter, "topCenter" : vector(15, -5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o156", { "bottomCenter" : vector(15, 5, 105) * millimeter, "topCenter" : vector(15, 5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o157", { "bottomCenter" : vector(15, 15, 105) * millimeter, "topCenter" : vector(15, 15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o158", { "bottomCenter" : vector(15, 25, 105) * millimeter, "topCenter" : vector(15, 25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o159", { "bottomCenter" : vector(15, 35, 105) * millimeter, "topCenter" : vector(15, 35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o160", { "bottomCenter" : vector(15, 45, 105) * millimeter, "topCenter" : vector(15, 45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o161", { "bottomCenter" : vector(15, 55, 105) * millimeter, "topCenter" : vector(15, 55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o162", { "bottomCenter" : vector(15, 65, 105) * millimeter, "topCenter" : vector(15, 65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o163", { "bottomCenter" : vector(25, -65, 105) * millimeter, "topCenter" : vector(25, -65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o164", { "bottomCenter" : vector(25, -55, 105) * millimeter, "topCenter" : vector(25, -55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o165", { "bottomCenter" : vector(25, -45, 105) * millimeter, "topCenter" : vector(25, -45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o166", { "bottomCenter" : vector(25, -35, 105) * millimeter, "topCenter" : vector(25, -35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o167", { "bottomCenter" : vector(25, -25, 105) * millimeter, "topCenter" : vector(25, -25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o168", { "bottomCenter" : vector(25, -15, 105) * millimeter, "topCenter" : vector(25, -15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o169", { "bottomCenter" : vector(25, -5, 105) * millimeter, "topCenter" : vector(25, -5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o170", { "bottomCenter" : vector(25, 5, 105) * millimeter, "topCenter" : vector(25, 5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o171", { "bottomCenter" : vector(25, 15, 105) * millimeter, "topCenter" : vector(25, 15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o172", { "bottomCenter" : vector(25, 25, 105) * millimeter, "topCenter" : vector(25, 25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o173", { "bottomCenter" : vector(25, 35, 105) * millimeter, "topCenter" : vector(25, 35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o174", { "bottomCenter" : vector(25, 45, 105) * millimeter, "topCenter" : vector(25, 45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o175", { "bottomCenter" : vector(25, 55, 105) * millimeter, "topCenter" : vector(25, 55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o176", { "bottomCenter" : vector(25, 65, 105) * millimeter, "topCenter" : vector(25, 65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o177", { "bottomCenter" : vector(35, -65, 105) * millimeter, "topCenter" : vector(35, -65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o178", { "bottomCenter" : vector(35, -55, 105) * millimeter, "topCenter" : vector(35, -55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o179", { "bottomCenter" : vector(35, -45, 105) * millimeter, "topCenter" : vector(35, -45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o180", { "bottomCenter" : vector(35, -35, 105) * millimeter, "topCenter" : vector(35, -35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o181", { "bottomCenter" : vector(35, -25, 105) * millimeter, "topCenter" : vector(35, -25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o182", { "bottomCenter" : vector(35, -15, 105) * millimeter, "topCenter" : vector(35, -15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o183", { "bottomCenter" : vector(35, -5, 105) * millimeter, "topCenter" : vector(35, -5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o184", { "bottomCenter" : vector(35, 5, 105) * millimeter, "topCenter" : vector(35, 5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o185", { "bottomCenter" : vector(35, 15, 105) * millimeter, "topCenter" : vector(35, 15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o186", { "bottomCenter" : vector(35, 25, 105) * millimeter, "topCenter" : vector(35, 25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o187", { "bottomCenter" : vector(35, 35, 105) * millimeter, "topCenter" : vector(35, 35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o188", { "bottomCenter" : vector(35, 45, 105) * millimeter, "topCenter" : vector(35, 45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o189", { "bottomCenter" : vector(35, 55, 105) * millimeter, "topCenter" : vector(35, 55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o190", { "bottomCenter" : vector(35, 65, 105) * millimeter, "topCenter" : vector(35, 65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o191", { "bottomCenter" : vector(45, -65, 105) * millimeter, "topCenter" : vector(45, -65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o192", { "bottomCenter" : vector(45, -55, 105) * millimeter, "topCenter" : vector(45, -55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o193", { "bottomCenter" : vector(45, -45, 105) * millimeter, "topCenter" : vector(45, -45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o194", { "bottomCenter" : vector(45, -35, 105) * millimeter, "topCenter" : vector(45, -35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o195", { "bottomCenter" : vector(45, -25, 105) * millimeter, "topCenter" : vector(45, -25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o196", { "bottomCenter" : vector(45, -15, 105) * millimeter, "topCenter" : vector(45, -15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o197", { "bottomCenter" : vector(45, -5, 105) * millimeter, "topCenter" : vector(45, -5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o198", { "bottomCenter" : vector(45, 5, 105) * millimeter, "topCenter" : vector(45, 5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o199", { "bottomCenter" : vector(45, 15, 105) * millimeter, "topCenter" : vector(45, 15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o200", { "bottomCenter" : vector(45, 25, 105) * millimeter, "topCenter" : vector(45, 25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o201", { "bottomCenter" : vector(45, 35, 105) * millimeter, "topCenter" : vector(45, 35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o202", { "bottomCenter" : vector(45, 45, 105) * millimeter, "topCenter" : vector(45, 45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o203", { "bottomCenter" : vector(45, 55, 105) * millimeter, "topCenter" : vector(45, 55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o204", { "bottomCenter" : vector(45, 65, 105) * millimeter, "topCenter" : vector(45, 65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o205", { "bottomCenter" : vector(55, -65, 105) * millimeter, "topCenter" : vector(55, -65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o206", { "bottomCenter" : vector(55, -55, 105) * millimeter, "topCenter" : vector(55, -55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o207", { "bottomCenter" : vector(55, -45, 105) * millimeter, "topCenter" : vector(55, -45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o208", { "bottomCenter" : vector(55, -35, 105) * millimeter, "topCenter" : vector(55, -35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o209", { "bottomCenter" : vector(55, -25, 105) * millimeter, "topCenter" : vector(55, -25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o210", { "bottomCenter" : vector(55, -15, 105) * millimeter, "topCenter" : vector(55, -15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o211", { "bottomCenter" : vector(55, -5, 105) * millimeter, "topCenter" : vector(55, -5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o212", { "bottomCenter" : vector(55, 5, 105) * millimeter, "topCenter" : vector(55, 5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o213", { "bottomCenter" : vector(55, 15, 105) * millimeter, "topCenter" : vector(55, 15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o214", { "bottomCenter" : vector(55, 25, 105) * millimeter, "topCenter" : vector(55, 25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o215", { "bottomCenter" : vector(55, 35, 105) * millimeter, "topCenter" : vector(55, 35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o216", { "bottomCenter" : vector(55, 45, 105) * millimeter, "topCenter" : vector(55, 45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o217", { "bottomCenter" : vector(55, 55, 105) * millimeter, "topCenter" : vector(55, 55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o218", { "bottomCenter" : vector(55, 65, 105) * millimeter, "topCenter" : vector(55, 65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o219", { "bottomCenter" : vector(65, -65, 105) * millimeter, "topCenter" : vector(65, -65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o220", { "bottomCenter" : vector(65, -55, 105) * millimeter, "topCenter" : vector(65, -55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o221", { "bottomCenter" : vector(65, -45, 105) * millimeter, "topCenter" : vector(65, -45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o222", { "bottomCenter" : vector(65, -35, 105) * millimeter, "topCenter" : vector(65, -35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o223", { "bottomCenter" : vector(65, -25, 105) * millimeter, "topCenter" : vector(65, -25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o224", { "bottomCenter" : vector(65, -15, 105) * millimeter, "topCenter" : vector(65, -15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o225", { "bottomCenter" : vector(65, -5, 105) * millimeter, "topCenter" : vector(65, -5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o226", { "bottomCenter" : vector(65, 5, 105) * millimeter, "topCenter" : vector(65, 5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o227", { "bottomCenter" : vector(65, 15, 105) * millimeter, "topCenter" : vector(65, 15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o228", { "bottomCenter" : vector(65, 25, 105) * millimeter, "topCenter" : vector(65, 25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o229", { "bottomCenter" : vector(65, 35, 105) * millimeter, "topCenter" : vector(65, 35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o230", { "bottomCenter" : vector(65, 45, 105) * millimeter, "topCenter" : vector(65, 45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o231", { "bottomCenter" : vector(65, 55, 105) * millimeter, "topCenter" : vector(65, 55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o232", { "bottomCenter" : vector(65, 65, 105) * millimeter, "topCenter" : vector(65, 65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o233", { "bottomCenter" : vector(75, -65, 105) * millimeter, "topCenter" : vector(75, -65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o234", { "bottomCenter" : vector(75, -55, 105) * millimeter, "topCenter" : vector(75, -55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o235", { "bottomCenter" : vector(75, -45, 105) * millimeter, "topCenter" : vector(75, -45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o236", { "bottomCenter" : vector(75, -35, 105) * millimeter, "topCenter" : vector(75, -35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o237", { "bottomCenter" : vector(75, -25, 105) * millimeter, "topCenter" : vector(75, -25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o238", { "bottomCenter" : vector(75, -15, 105) * millimeter, "topCenter" : vector(75, -15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o239", { "bottomCenter" : vector(75, -5, 105) * millimeter, "topCenter" : vector(75, -5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o240", { "bottomCenter" : vector(75, 5, 105) * millimeter, "topCenter" : vector(75, 5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o241", { "bottomCenter" : vector(85, -65, 105) * millimeter, "topCenter" : vector(85, -65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o242", { "bottomCenter" : vector(85, -55, 105) * millimeter, "topCenter" : vector(85, -55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o243", { "bottomCenter" : vector(85, -45, 105) * millimeter, "topCenter" : vector(85, -45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o244", { "bottomCenter" : vector(85, -35, 105) * millimeter, "topCenter" : vector(85, -35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o245", { "bottomCenter" : vector(85, -25, 105) * millimeter, "topCenter" : vector(85, -25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o246", { "bottomCenter" : vector(85, -15, 105) * millimeter, "topCenter" : vector(85, -15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o247", { "bottomCenter" : vector(85, -5, 105) * millimeter, "topCenter" : vector(85, -5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o248", { "bottomCenter" : vector(85, 5, 105) * millimeter, "topCenter" : vector(85, 5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o249", { "bottomCenter" : vector(95, -65, 105) * millimeter, "topCenter" : vector(95, -65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o250", { "bottomCenter" : vector(95, -55, 105) * millimeter, "topCenter" : vector(95, -55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o251", { "bottomCenter" : vector(95, -45, 105) * millimeter, "topCenter" : vector(95, -45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o252", { "bottomCenter" : vector(95, -35, 105) * millimeter, "topCenter" : vector(95, -35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o253", { "bottomCenter" : vector(95, -25, 105) * millimeter, "topCenter" : vector(95, -25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o254", { "bottomCenter" : vector(95, -15, 105) * millimeter, "topCenter" : vector(95, -15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o255", { "bottomCenter" : vector(95, -5, 105) * millimeter, "topCenter" : vector(95, -5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o256", { "bottomCenter" : vector(95, 5, 105) * millimeter, "topCenter" : vector(95, 5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o257", { "bottomCenter" : vector(105, -65, 105) * millimeter, "topCenter" : vector(105, -65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o258", { "bottomCenter" : vector(105, -55, 105) * millimeter, "topCenter" : vector(105, -55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o259", { "bottomCenter" : vector(105, -45, 105) * millimeter, "topCenter" : vector(105, -45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o260", { "bottomCenter" : vector(105, -35, 105) * millimeter, "topCenter" : vector(105, -35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o261", { "bottomCenter" : vector(105, -25, 105) * millimeter, "topCenter" : vector(105, -25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o262", { "bottomCenter" : vector(105, -15, 105) * millimeter, "topCenter" : vector(105, -15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o263", { "bottomCenter" : vector(105, -5, 105) * millimeter, "topCenter" : vector(105, -5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o264", { "bottomCenter" : vector(105, 5, 105) * millimeter, "topCenter" : vector(105, 5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o265", { "bottomCenter" : vector(105, 15, 105) * millimeter, "topCenter" : vector(105, 15, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o266", { "bottomCenter" : vector(105, 25, 105) * millimeter, "topCenter" : vector(105, 25, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o267", { "bottomCenter" : vector(105, 35, 105) * millimeter, "topCenter" : vector(105, 35, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o268", { "bottomCenter" : vector(105, 45, 105) * millimeter, "topCenter" : vector(105, 45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o269", { "bottomCenter" : vector(105, 55, 105) * millimeter, "topCenter" : vector(105, 55, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o270", { "bottomCenter" : vector(105, 65, 105) * millimeter, "topCenter" : vector(105, 65, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o271", { "bottomCenter" : vector(110.1, 5, 105) * millimeter, "topCenter" : vector(110.1, 5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o272", { "bottomCenter" : vector(110.1, 45, 105) * millimeter, "topCenter" : vector(110.1, 45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o273", { "bottomCenter" : vector(-110.1, 5, 105) * millimeter, "topCenter" : vector(-110.1, 5, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o274", { "bottomCenter" : vector(-110.1, 45, 105) * millimeter, "topCenter" : vector(-110.1, 45, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o275", { "bottomCenter" : vector(5, -69.6, 105) * millimeter, "topCenter" : vector(5, -69.6, 110) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o276", { "bottomCenter" : vector(5, 69.6, 105) * millimeter, "topCenter" : vector(5, 69.6, 110) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkZwischenboden_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Zwischenboden (Durchlass Steigleitungen, Ablass-Schlitze)", color(0.78, 0.8, 0.82));
}

function pk_pkOCSHalterHi(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkOCSHalterHi_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-70.4, -52, 109) * millimeter, "corner2" : vector(-43.6, 33, 113) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-49.1, -47.3, 112.99) * millimeter, "topCenter" : vector(-49.1, -47.3, 137) * millimeter, "radius" : 2.5 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-65.5, -47.5, 112.99) * millimeter, "topCenter" : vector(-65.5, -47.5, 137) * millimeter, "radius" : 2.5 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(-49.1, 21, 112.99) * millimeter, "topCenter" : vector(-49.1, 21, 137) * millimeter, "radius" : 2.5 * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(-65.5, 24.5, 112.99) * millimeter, "topCenter" : vector(-65.5, 24.5, 137) * millimeter, "radius" : 2.5 * millimeter });
    fCuboid(context, A0 + "s5", { "corner1" : vector(-51.6, -47.3, 112.99) * millimeter, "corner2" : vector(-46.6, -39.3, 137) * millimeter });
    fCuboid(context, A0 + "s6", { "corner1" : vector(-68, -47.5, 112.99) * millimeter, "corner2" : vector(-63, -39.5, 137) * millimeter });
    fCuboid(context, A0 + "s7", { "corner1" : vector(-51.6, 13, 112.99) * millimeter, "corner2" : vector(-46.6, 21, 137) * millimeter });
    fCuboid(context, A0 + "s8", { "corner1" : vector(-68, 16.5, 112.99) * millimeter, "corner2" : vector(-63, 24.5, 137) * millimeter });
    fCylinder(context, A0 + "s9", { "bottomCenter" : vector(-49.1, -47.3, 136.99) * millimeter, "topCenter" : vector(-49.1, -47.3, 139.7) * millimeter, "radius" : 1.3 * millimeter });
    coneOp(context, A0 + "s10", vector(-49.1, -47.3, 139.69) * millimeter, vector(-49.1, -47.3, 140.5) * millimeter, 1.3, 0.8);
    fCuboid(context, A0 + "s11", { "corner1" : vector(-45.8, -31.75, 112.99) * millimeter, "corner2" : vector(-43.6, -21.75, 139.7) * millimeter });
    fCylinder(context, A0 + "s12", { "bottomCenter" : vector(-45.4, -21.75, 139.7) * millimeter, "topCenter" : vector(-45.4, -31.75, 139.7) * millimeter, "radius" : 1.2 * millimeter });
    fCuboid(context, A0 + "s13", { "corner1" : vector(-70, -31.75, 112.99) * millimeter, "corner2" : vector(-67.8, -21.75, 139.7) * millimeter });
    fCylinder(context, A0 + "s14", { "bottomCenter" : vector(-68, -21.75, 139.7) * millimeter, "topCenter" : vector(-68, -31.75, 139.7) * millimeter, "radius" : 1.2 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkOCSHalterHi_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkOCSHalterHi_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-55, 5, 114) * millimeter, "topCenter" : vector(-55, 5, 108) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(-55, -35, 114) * millimeter, "topCenter" : vector(-55, -35, 108) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkOCSHalterHi_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "OCS Hi: Dev-Wand Steckhalter OCS hi", color(0.78, 0.8, 0.82));
}

function pk_pkOCSHi(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkOCSHi_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-67.8, -71.75, 137) * millimeter, "corner2" : vector(-46, 48.75, 138.5) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(-62.1, -71.75, 124.99) * millimeter, "corner2" : vector(-51.7, 48.75, 137.01) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(-67.8, -14.75, 124.49) * millimeter, "corner2" : vector(-46, -8.25, 137.01) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkOCSHi_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkOCSHi_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-48.4, -68.25, 136) * millimeter, "topCenter" : vector(-48.4, -68.25, 139.5) * millimeter, "radius" : 1.75 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(-49.1, -47.3, 136) * millimeter, "topCenter" : vector(-49.1, -47.3, 139.5) * millimeter, "radius" : 1.75 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(-65.5, -47.5, 136) * millimeter, "topCenter" : vector(-65.5, -47.5, 139.5) * millimeter, "radius" : 1.75 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(-49.1, 21, 136) * millimeter, "topCenter" : vector(-49.1, 21, 139.5) * millimeter, "radius" : 1.75 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(-65.5, 24.5, 136) * millimeter, "topCenter" : vector(-65.5, 24.5, 139.5) * millimeter, "radius" : 1.75 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkOCSHi_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "pkOCSHi_a2";
    fCuboid(context, A2 + "s0", { "corner1" : vector(-51.7, -65.95, 138.49) * millimeter, "corner2" : vector(-46, -54.75, 144.51) * millimeter });
    fCuboid(context, A2 + "s1", { "corner1" : vector(-51.7, 32.35, 138.49) * millimeter, "corner2" : vector(-46, 41.05, 144.51) * millimeter });
    fCuboid(context, A2 + "s2", { "corner1" : vector(-68, -1.35, 138.49) * millimeter, "corner2" : vector(-63.2, 9.25, 144.51) * millimeter });
    fCylinder(context, A2 + "s3", { "bottomCenter" : vector(-56.9, -52.5, 131) * millimeter, "topCenter" : vector(-38.5, -52.5, 131) * millimeter, "radius" : 2.75 * millimeter });
    fCylinder(context, A2 + "s4", { "bottomCenter" : vector(-56.9, 29.5, 131) * millimeter, "topCenter" : vector(-38.5, 29.5, 131) * millimeter, "radius" : 2.75 * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "pkOCSHi_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), "OCS Hi: OCS hi 3F 3.0 (Dummy)", color(0.55, 0.75, 0.92));
}

function pk_pkOCSHalterLo(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkOCSHalterLo_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(44, -74, 109) * millimeter, "corner2" : vector(69.4, 5, 113) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(47.75, -70.4, 112.99) * millimeter, "topCenter" : vector(47.75, -70.4, 122.7) * millimeter, "radius" : 3.5 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(66.25, -70.4, 112.99) * millimeter, "topCenter" : vector(66.25, -70.4, 122.7) * millimeter, "radius" : 3.5 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(47.75, 1.6, 112.99) * millimeter, "topCenter" : vector(47.75, 1.6, 122.7) * millimeter, "radius" : 3.5 * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(66.25, 1.6, 112.99) * millimeter, "topCenter" : vector(66.25, 1.6, 122.7) * millimeter, "radius" : 3.5 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkOCSHalterLo_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkOCSHalterLo_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(47.75, -70.4, 108) * millimeter, "topCenter" : vector(47.75, -70.4, 123.7) * millimeter, "radius" : 1.2 * millimeter });
    fCuboid(context, C1 + "o1", { "corner1" : vector(41.75, -72.5, 119.6) * millimeter, "corner2" : vector(47.75, -68.3, 121.5) * millimeter });
    pgOp(context, C1 + "o2", vector(47.75, -70.4, 108) * millimeter, vector(-1, 0, 0), vector(0, -1, 0), [[2.425, 0], [1.212, 2.1], [-1.212, 2.1], [-2.425, 0], [-1.212, -2.1], [1.212, -2.1]], 4);
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(66.25, -70.4, 108) * millimeter, "topCenter" : vector(66.25, -70.4, 123.7) * millimeter, "radius" : 1.2 * millimeter });
    fCuboid(context, C1 + "o4", { "corner1" : vector(66.25, -72.5, 119.6) * millimeter, "corner2" : vector(72.25, -68.3, 121.5) * millimeter });
    pgOp(context, C1 + "o5", vector(66.25, -70.4, 108) * millimeter, vector(-1, 0, 0), vector(0, -1, 0), [[2.425, 0], [1.212, 2.1], [-1.212, 2.1], [-2.425, 0], [-1.212, -2.1], [1.212, -2.1]], 4);
    fCylinder(context, C1 + "o6", { "bottomCenter" : vector(47.75, 1.6, 108) * millimeter, "topCenter" : vector(47.75, 1.6, 123.7) * millimeter, "radius" : 1.2 * millimeter });
    fCuboid(context, C1 + "o7", { "corner1" : vector(41.75, -0.5, 119.6) * millimeter, "corner2" : vector(47.75, 3.7, 121.5) * millimeter });
    pgOp(context, C1 + "o8", vector(47.75, 1.6, 108) * millimeter, vector(-1, 0, 0), vector(0, -1, 0), [[2.425, 0], [1.212, 2.1], [-1.212, 2.1], [-2.425, 0], [-1.212, -2.1], [1.212, -2.1]], 4);
    fCylinder(context, C1 + "o9", { "bottomCenter" : vector(66.25, 1.6, 108) * millimeter, "topCenter" : vector(66.25, 1.6, 123.7) * millimeter, "radius" : 1.2 * millimeter });
    fCuboid(context, C1 + "o10", { "corner1" : vector(66.25, -0.5, 119.6) * millimeter, "corner2" : vector(72.25, 3.7, 121.5) * millimeter });
    pgOp(context, C1 + "o11", vector(66.25, 1.6, 108) * millimeter, vector(-1, 0, 0), vector(0, -1, 0), [[2.425, 0], [1.212, 2.1], [-1.212, 2.1], [-2.425, 0], [-1.212, -2.1], [1.212, -2.1]], 4);
    fCylinder(context, C1 + "o12", { "bottomCenter" : vector(55, -5, 114) * millimeter, "topCenter" : vector(55, -5, 108) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o13", { "bottomCenter" : vector(55, -35, 114) * millimeter, "topCenter" : vector(55, -35, 108) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkOCSHalterLo_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "OCS Lo: Dev-Wand Steckhalter OCS lo", color(0.78, 0.8, 0.82));
}

function pk_pkOCSLo(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkOCSLo_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(45, -74, 122.7) * millimeter, "corner2" : vector(69, 5, 124.3) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(50.3, -74, 124.29) * millimeter, "corner2" : vector(63.7, 5, 137.71) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(45, -40, 124.29) * millimeter, "corner2" : vector(69, -28, 141.71) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkOCSLo_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkOCSLo_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(47.75, -70.4, 121.7) * millimeter, "topCenter" : vector(47.75, -70.4, 125.3) * millimeter, "radius" : 1.75 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(66.25, -70.4, 121.7) * millimeter, "topCenter" : vector(66.25, -70.4, 125.3) * millimeter, "radius" : 1.75 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(47.75, 1.6, 121.7) * millimeter, "topCenter" : vector(47.75, 1.6, 125.3) * millimeter, "radius" : 1.75 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(66.25, 1.6, 121.7) * millimeter, "topCenter" : vector(66.25, 1.6, 125.3) * millimeter, "radius" : 1.75 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkOCSLo_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "pkOCSLo_a2";
    fCuboid(context, A2 + "s0", { "corner1" : vector(63, -54, 116.69) * millimeter, "corner2" : vector(69, -44, 122.71) * millimeter });
    fCylinder(context, A2 + "s1", { "bottomCenter" : vector(57, -52.5, 131) * millimeter, "topCenter" : vector(39.5, -52.5, 131) * millimeter, "radius" : 2.75 * millimeter });
    fCylinder(context, A2 + "s2", { "bottomCenter" : vector(57, -14, 131) * millimeter, "topCenter" : vector(39.5, -14, 131) * millimeter, "radius" : 2.75 * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "pkOCSLo_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), "OCS Lo: OCS lo 3FRL 2.0 (Dummy)", color(0.55, 0.75, 0.92));
}

function pk_pkOCSHalterMix(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkOCSHalterMix_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-0.5, 50.6, 109) * millimeter, "corner2" : vector(84.5, 79.5, 113) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(4.2, 56.1, 112.99) * millimeter, "topCenter" : vector(4.2, 56.1, 137) * millimeter, "radius" : 2.5 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(4, 72.5, 112.99) * millimeter, "topCenter" : vector(4, 72.5, 137) * millimeter, "radius" : 2.5 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(72.5, 56.1, 112.99) * millimeter, "topCenter" : vector(72.5, 56.1, 137) * millimeter, "radius" : 2.5 * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(76, 72.5, 112.99) * millimeter, "topCenter" : vector(76, 72.5, 137) * millimeter, "radius" : 2.5 * millimeter });
    fCuboid(context, A0 + "s5", { "corner1" : vector(4.2, 53.6, 112.99) * millimeter, "corner2" : vector(12.2, 58.6, 137) * millimeter });
    fCuboid(context, A0 + "s6", { "corner1" : vector(4, 70, 112.99) * millimeter, "corner2" : vector(12, 75, 137) * millimeter });
    fCuboid(context, A0 + "s7", { "corner1" : vector(64.5, 53.6, 112.99) * millimeter, "corner2" : vector(72.5, 58.6, 137) * millimeter });
    fCuboid(context, A0 + "s8", { "corner1" : vector(68, 70, 112.99) * millimeter, "corner2" : vector(76, 75, 137) * millimeter });
    fCylinder(context, A0 + "s9", { "bottomCenter" : vector(4.2, 56.1, 136.99) * millimeter, "topCenter" : vector(4.2, 56.1, 139.7) * millimeter, "radius" : 1.3 * millimeter });
    coneOp(context, A0 + "s10", vector(4.2, 56.1, 139.69) * millimeter, vector(4.2, 56.1, 140.5) * millimeter, 1.3, 0.8);
    fCuboid(context, A0 + "s11", { "corner1" : vector(19.75, 50.6, 112.99) * millimeter, "corner2" : vector(29.75, 52.8, 139.7) * millimeter });
    fCylinder(context, A0 + "s12", { "bottomCenter" : vector(29.75, 52.4, 139.7) * millimeter, "topCenter" : vector(19.75, 52.4, 139.7) * millimeter, "radius" : 1.2 * millimeter });
    fCuboid(context, A0 + "s13", { "corner1" : vector(19.75, 74.8, 112.99) * millimeter, "corner2" : vector(29.75, 77, 139.7) * millimeter });
    fCylinder(context, A0 + "s14", { "bottomCenter" : vector(29.75, 75, 139.7) * millimeter, "topCenter" : vector(19.75, 75, 139.7) * millimeter, "radius" : 1.2 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkOCSHalterMix_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkOCSHalterMix_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(55, 55, 114) * millimeter, "topCenter" : vector(55, 55, 108) * millimeter, "radius" : 3.75 * millimeter });
    fCuboid(context, C1 + "o1", { "corner1" : vector(51.25, 49.6, 108) * millimeter, "corner2" : vector(58.75, 55, 114) * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(35, 55, 114) * millimeter, "topCenter" : vector(35, 55, 108) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(65, 75, 114) * millimeter, "topCenter" : vector(65, 75, 108) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkOCSHalterMix_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "OCS Mix: Dev-Wand Steckhalter OCS mix", color(0.78, 0.8, 0.82));
}

function pk_pkOCSMix(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkOCSMix_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-20.25, 53, 137) * millimeter, "corner2" : vector(100.25, 74.8, 138.5) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(-20.25, 58.7, 124.99) * millimeter, "corner2" : vector(100.25, 69.1, 137.01) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(36.75, 53, 124.49) * millimeter, "corner2" : vector(43.25, 74.8, 137.01) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkOCSMix_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkOCSMix_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-16.75, 55.4, 136) * millimeter, "topCenter" : vector(-16.75, 55.4, 139.5) * millimeter, "radius" : 1.75 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(4.2, 56.1, 136) * millimeter, "topCenter" : vector(4.2, 56.1, 139.5) * millimeter, "radius" : 1.75 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(4, 72.5, 136) * millimeter, "topCenter" : vector(4, 72.5, 139.5) * millimeter, "radius" : 1.75 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(72.5, 56.1, 136) * millimeter, "topCenter" : vector(72.5, 56.1, 139.5) * millimeter, "radius" : 1.75 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(76, 72.5, 136) * millimeter, "topCenter" : vector(76, 72.5, 139.5) * millimeter, "radius" : 1.75 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkOCSMix_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "pkOCSMix_a2";
    fCuboid(context, A2 + "s0", { "corner1" : vector(-14.45, 53, 138.49) * millimeter, "corner2" : vector(-3.25, 58.7, 144.51) * millimeter });
    fCuboid(context, A2 + "s1", { "corner1" : vector(83.85, 53, 138.49) * millimeter, "corner2" : vector(92.55, 58.7, 144.51) * millimeter });
    fCuboid(context, A2 + "s2", { "corner1" : vector(50.15, 70.2, 138.49) * millimeter, "corner2" : vector(60.75, 75, 144.51) * millimeter });
    fCylinder(context, A2 + "s3", { "bottomCenter" : vector(-1, 63.9, 131) * millimeter, "topCenter" : vector(-1, 45.5, 131) * millimeter, "radius" : 2.75 * millimeter });
    fCylinder(context, A2 + "s4", { "bottomCenter" : vector(81, 63.9, 131) * millimeter, "topCenter" : vector(81, 45.5, 131) * millimeter, "radius" : 2.75 * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "pkOCSMix_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), "OCS Mix: OCS mix 3F 3.0 (Dummy)", color(0.55, 0.75, 0.92));
}

function pk_pkTStueck(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkTStueck_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-6, 22.5, 126) * millimeter, "corner2" : vector(4, 32.5, 136) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(-5.5, 23, 109) * millimeter, "corner2" : vector(3.5, 32, 126.01) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(-7, 12.5, 109) * millimeter, "corner2" : vector(5, 42.5, 112) * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(-6, 27.5, 131) * millimeter, "topCenter" : vector(-18, 27.5, 131) * millimeter, "radius" : 4 * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(-1, 22.5, 131) * millimeter, "topCenter" : vector(-1, 10.5, 131) * millimeter, "radius" : 4 * millimeter });
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(-1, 32.5, 131) * millimeter, "topCenter" : vector(-1, 44.5, 131) * millimeter, "radius" : 4 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkTStueck_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "T-Stück 6/12 (neu)", color(0.55, 0.55, 0.85));
}

function pk_pkTraegerPi(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkTraegerPi_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-91, -35, 158) * millimeter, "corner2" : vector(-19, 25, 161) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-26, -29.5, 160.99) * millimeter, "topCenter" : vector(-26, -29.5, 169) * millimeter, "radius" : 3 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-26, 19.5, 160.99) * millimeter, "topCenter" : vector(-26, 19.5, 169) * millimeter, "radius" : 3 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(-84, -29.5, 160.99) * millimeter, "topCenter" : vector(-84, -29.5, 169) * millimeter, "radius" : 3 * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(-84, 19.5, 160.99) * millimeter, "topCenter" : vector(-84, 19.5, 169) * millimeter, "radius" : 3 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkTraegerPi_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkTraegerPi_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-26, -29.5, 159) * millimeter, "topCenter" : vector(-26, -29.5, 170) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(-26, 19.5, 159) * millimeter, "topCenter" : vector(-26, 19.5, 170) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(-84, -29.5, 159) * millimeter, "topCenter" : vector(-84, -29.5, 170) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(-84, 19.5, 159) * millimeter, "topCenter" : vector(-84, 19.5, 170) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(-35, -25, 157) * millimeter, "topCenter" : vector(-35, -25, 162) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o5", { "bottomCenter" : vector(-35, 15, 157) * millimeter, "topCenter" : vector(-35, 15, 162) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o6", { "bottomCenter" : vector(-75, -25, 157) * millimeter, "topCenter" : vector(-75, -25, 162) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o7", { "bottomCenter" : vector(-75, 15, 157) * millimeter, "topCenter" : vector(-75, 15, 162) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkTraegerPi_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Aufsatz: Dev-Wand Träger Pi (58 x 49, M2,5)", color(0.78, 0.8, 0.82));
}

function pk_pkPi(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkPi_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-97.5, -40, 169) * millimeter, "corner2" : vector(-12.5, 30, 199) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkPi_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Aufsatz: Raspberry Pi (Dummy)", color(0.1, 0.45, 0.2));
}

function pk_pkTraegerPico(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkTraegerPico_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(9, -35, 158) * millimeter, "corner2" : vector(81, 25, 161) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(74, -29.5, 160.99) * millimeter, "topCenter" : vector(74, -29.5, 169) * millimeter, "radius" : 3 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(74, 19.5, 160.99) * millimeter, "topCenter" : vector(74, 19.5, 169) * millimeter, "radius" : 3 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(16, -29.5, 160.99) * millimeter, "topCenter" : vector(16, -29.5, 169) * millimeter, "radius" : 3 * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(16, 19.5, 160.99) * millimeter, "topCenter" : vector(16, 19.5, 169) * millimeter, "radius" : 3 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkTraegerPico_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkTraegerPico_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(74, -29.5, 159) * millimeter, "topCenter" : vector(74, -29.5, 170) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(74, 19.5, 159) * millimeter, "topCenter" : vector(74, 19.5, 170) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(16, -29.5, 159) * millimeter, "topCenter" : vector(16, -29.5, 170) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(16, 19.5, 159) * millimeter, "topCenter" : vector(16, 19.5, 170) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(65, -25, 157) * millimeter, "topCenter" : vector(65, -25, 162) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o5", { "bottomCenter" : vector(65, 15, 157) * millimeter, "topCenter" : vector(65, 15, 162) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o6", { "bottomCenter" : vector(25, -25, 157) * millimeter, "topCenter" : vector(25, -25, 162) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o7", { "bottomCenter" : vector(25, 15, 157) * millimeter, "topCenter" : vector(25, 15, 162) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkTraegerPico_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Aufsatz: Dev-Wand Träger Pico (58 x 49, M2,5)", color(0.78, 0.8, 0.82));
}

function pk_pkPico(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkPico_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(0, -37, 169) * millimeter, "corner2" : vector(90, 27, 181) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkPico_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Aufsatz: BTT SKR Pico (Dummy)", color(0.1, 0.45, 0.2));
}

function pk_pkSchlauchHiT(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkSchlauchHiT_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-46, 29.5, 131) * millimeter, "topCenter" : vector(-34.355, 29.5, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-35.554, 29.524, 131) * millimeter, "topCenter" : vector(-32.397, 29.396, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-33.592, 29.493, 131) * millimeter, "topCenter" : vector(-30.457, 29.107, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(-31.64, 29.302, 131) * millimeter, "topCenter" : vector(-28.546, 28.662, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(-29.716, 28.929, 131) * millimeter, "topCenter" : vector(-26.284, 28.071, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(-27.454, 28.338, 131) * millimeter, "topCenter" : vector(-24.36, 27.698, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s6", { "bottomCenter" : vector(-25.543, 27.893, 131) * millimeter, "topCenter" : vector(-22.408, 27.507, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s7", { "bottomCenter" : vector(-23.603, 27.604, 131) * millimeter, "topCenter" : vector(-20.446, 27.476, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s8", { "bottomCenter" : vector(-21.645, 27.5, 131) * millimeter, "topCenter" : vector(-6, 27.5, 131) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkSchlauchHiT_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch hi -> T (6/12, R 24, 40 mm)", color(0.45, 0.68, 0.92));
}

function pk_pkSchlauchLoT(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkSchlauchLoT_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(45, -14, 131) * millimeter, "topCenter" : vector(22.4, -14, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(23.599, -14.031, 131) * millimeter, "topCenter" : vector(19.892, -13.837, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(21.084, -13.962, 131) * millimeter, "topCenter" : vector(17.418, -13.382, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(18.59, -13.631, 131) * millimeter, "topCenter" : vector(15.004, -12.67, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(16.144, -13.04, 131) * millimeter, "topCenter" : vector(12.678, -11.71, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(13.773, -12.197, 131) * millimeter, "topCenter" : vector(10.465, -10.512, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s6", { "bottomCenter" : vector(11.503, -11.111, 131) * millimeter, "topCenter" : vector(8.39, -9.09, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s7", { "bottomCenter" : vector(9.359, -9.794, 131) * millimeter, "topCenter" : vector(6.475, -7.458, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s8", { "bottomCenter" : vector(7.365, -8.26, 131) * millimeter, "topCenter" : vector(4.74, -5.635, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s9", { "bottomCenter" : vector(5.542, -6.525, 131) * millimeter, "topCenter" : vector(3.206, -3.641, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s10", { "bottomCenter" : vector(3.91, -4.61, 131) * millimeter, "topCenter" : vector(1.889, -1.497, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s11", { "bottomCenter" : vector(2.488, -2.535, 131) * millimeter, "topCenter" : vector(0.803, 0.773, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s12", { "bottomCenter" : vector(1.29, -0.322, 131) * millimeter, "topCenter" : vector(-0.04, 3.144, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s13", { "bottomCenter" : vector(0.33, 2.004, 131) * millimeter, "topCenter" : vector(-0.631, 5.59, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s14", { "bottomCenter" : vector(-0.382, 4.418, 131) * millimeter, "topCenter" : vector(-0.962, 8.084, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s15", { "bottomCenter" : vector(-0.837, 6.892, 131) * millimeter, "topCenter" : vector(-1.031, 10.599, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s16", { "bottomCenter" : vector(-1, 9.4, 131) * millimeter, "topCenter" : vector(-1, 22.5, 131) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkSchlauchLoT_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch lo -> T (6/12, R 24, 72 mm)", color(0.45, 0.68, 0.92));
}

function pk_pkSchlauchTMix(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkSchlauchTMix_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-1, 32.5, 131) * millimeter, "topCenter" : vector(-1, 53, 131) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkSchlauchTMix_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch T -> Mix (6/12, R 24, 20 mm)", color(0.45, 0.68, 0.92));
}

function pk_pkSchlauchMixPatient(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkSchlauchMixPatient_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(81, 53, 131) * millimeter, "topCenter" : vector(81, 29.6, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(80.991, 30.8, 131.026) * millimeter, "topCenter" : vector(81.044, 27.41, 130.88) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(81.006, 28.604, 130.983) * millimeter, "topCenter" : vector(81.165, 25.242, 130.547) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(81.099, 26.426, 130.727) * millimeter, "topCenter" : vector(84.901, -33.726, 120.273) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(84.835, -32.542, 120.453) * millimeter, "topCenter" : vector(84.994, -35.904, 120.017) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(84.956, -34.71, 120.12) * millimeter, "topCenter" : vector(85.009, -38.1, 119.974) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s6", { "bottomCenter" : vector(85, -36.9, 120) * millimeter, "topCenter" : vector(85, -80.3, 120) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkSchlauchMixPatient_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch Mix -> Patient (6/12, R 24, 134 mm)", color(0.45, 0.68, 0.92));
}

function pk_pkBlendeAblassHiV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkBlendeAblassHiV8x14_a0";
    pgOp(context, A0 + "s0", vector(-85, 82.5, 100) * millimeter, vector(-1, 0, 0), vector(0, 0, 1), [[25, 21], [24.923, 21.78], [24.696, 22.531], [24.326, 23.222], [23.828, 23.828], [23.222, 24.326], [22.531, 24.696], [21.78, 24.923], [21, 25], [-21, 25], [-21.78, 24.923], [-22.531, 24.696], [-23.222, 24.326], [-23.828, 23.828], [-24.326, 23.222], [-24.696, 22.531], [-24.923, 21.78], [-25, 21], [-25, -21], [-24.923, -21.78], [-24.696, -22.531], [-24.326, -23.222], [-23.828, -23.828], [-23.222, -24.326], [-22.531, -24.696], [-21.78, -24.923], [-21, -25], [21, -25], [21.78, -24.923], [22.531, -24.696], [23.222, -24.326], [23.828, -23.828], [24.326, -23.222], [24.696, -22.531], [24.923, -21.78], [25, -21]], 4);
    pgOp(context, A0 + "s1", vector(-85, 80.3, 100) * millimeter, vector(-1, 0, 0), vector(0, 0, 1), [[14.7, 12], [14.648, 12.527], [14.494, 13.033], [14.245, 13.5], [13.909, 13.909], [13.5, 14.245], [13.033, 14.494], [12.527, 14.648], [12, 14.7], [-12, 14.7], [-12.527, 14.648], [-13.033, 14.494], [-13.5, 14.245], [-13.909, 13.909], [-14.245, 13.5], [-14.494, 13.033], [-14.648, 12.527], [-14.7, 12], [-14.7, -12], [-14.648, -12.527], [-14.494, -13.033], [-14.245, -13.5], [-13.909, -13.909], [-13.5, -14.245], [-13.033, -14.494], [-12.527, -14.648], [-12, -14.7], [12, -14.7], [12.527, -14.648], [13.033, -14.494], [13.5, -14.245], [13.909, -13.909], [14.245, -13.5], [14.494, -13.033], [14.648, -12.527], [14.7, -12]], 2.21);
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-85, 86, 100) * millimeter, "topCenter" : vector(-85, 99.9, 100) * millimeter, "radius" : 5 * millimeter });
    coneOp(context, A0 + "s3", vector(-85, 99.9, 100) * millimeter, vector(-85, 100.5, 100) * millimeter, 5, 4.4);
    coneOp(context, A0 + "s4", vector(-85, 86.2, 100) * millimeter, vector(-85, 88.5, 100) * millimeter, 7.3, 5);
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(-85, 80.8, 100) * millimeter, "topCenter" : vector(-85, 66.9, 100) * millimeter, "radius" : 5 * millimeter });
    coneOp(context, A0 + "s6", vector(-85, 66.9, 100) * millimeter, vector(-85, 66.3, 100) * millimeter, 5, 4.4);
    coneOp(context, A0 + "s7", vector(-85, 80.6, 100) * millimeter, vector(-85, 78.3, 100) * millimeter, 7.3, 5);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkBlendeAblassHiV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkBlendeAblassHiV8x14_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-85, 86, 100) * millimeter, "topCenter" : vector(-85, 65.3, 100) * millimeter, "radius" : 3.75 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(-85, 101.5, 100) * millimeter, "topCenter" : vector(-85, 85.5, 100) * millimeter, "radius" : 3.75 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(-65, 87.5, 80) * millimeter, "topCenter" : vector(-65, 81.5, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(-65, 87.5, 120) * millimeter, "topCenter" : vector(-65, 81.5, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(-105, 87.5, 80) * millimeter, "topCenter" : vector(-105, 81.5, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o5", { "bottomCenter" : vector(-105, 87.5, 120) * millimeter, "topCenter" : vector(-105, 81.5, 120) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkBlendeAblassHiV8x14_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Blende Ablass hi (innen 8x14)", color(0.35, 0.62, 0.45));
}

function pk_pkBlendeEingangHiV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkBlendeEingangHiV8x14_a0";
    pgOp(context, A0 + "s0", vector(-30, 82.5, 60) * millimeter, vector(-1, 0, 0), vector(0, 0, 1), [[25, 21], [24.923, 21.78], [24.696, 22.531], [24.326, 23.222], [23.828, 23.828], [23.222, 24.326], [22.531, 24.696], [21.78, 24.923], [21, 25], [-21, 25], [-21.78, 24.923], [-22.531, 24.696], [-23.222, 24.326], [-23.828, 23.828], [-24.326, 23.222], [-24.696, 22.531], [-24.923, 21.78], [-25, 21], [-25, -21], [-24.923, -21.78], [-24.696, -22.531], [-24.326, -23.222], [-23.828, -23.828], [-23.222, -24.326], [-22.531, -24.696], [-21.78, -24.923], [-21, -25], [21, -25], [21.78, -24.923], [22.531, -24.696], [23.222, -24.326], [23.828, -23.828], [24.326, -23.222], [24.696, -22.531], [24.923, -21.78], [25, -21]], 4);
    pgOp(context, A0 + "s1", vector(-30, 80.3, 60) * millimeter, vector(-1, 0, 0), vector(0, 0, 1), [[14.7, 12], [14.648, 12.527], [14.494, 13.033], [14.245, 13.5], [13.909, 13.909], [13.5, 14.245], [13.033, 14.494], [12.527, 14.648], [12, 14.7], [-12, 14.7], [-12.527, 14.648], [-13.033, 14.494], [-13.5, 14.245], [-13.909, 13.909], [-14.245, 13.5], [-14.494, 13.033], [-14.648, 12.527], [-14.7, 12], [-14.7, -12], [-14.648, -12.527], [-14.494, -13.033], [-14.245, -13.5], [-13.909, -13.909], [-13.5, -14.245], [-13.033, -14.494], [-12.527, -14.648], [-12, -14.7], [12, -14.7], [12.527, -14.648], [13.033, -14.494], [13.5, -14.245], [13.909, -13.909], [14.245, -13.5], [14.494, -13.033], [14.648, -12.527], [14.7, -12]], 2.21);
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-30, 86, 60) * millimeter, "topCenter" : vector(-30, 98.5, 60) * millimeter, "radius" : 3.5 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(-30, 88.5, 60) * millimeter, "topCenter" : vector(-30, 89, 60) * millimeter, "radius" : 3.75 * millimeter });
    coneOp(context, A0 + "s4", vector(-30, 89, 60) * millimeter, vector(-30, 91, 60) * millimeter, 3.75, 3.5);
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(-30, 91, 60) * millimeter, "topCenter" : vector(-30, 91.5, 60) * millimeter, "radius" : 3.75 * millimeter });
    coneOp(context, A0 + "s6", vector(-30, 91.5, 60) * millimeter, vector(-30, 93.5, 60) * millimeter, 3.75, 3.5);
    fCylinder(context, A0 + "s7", { "bottomCenter" : vector(-30, 93.5, 60) * millimeter, "topCenter" : vector(-30, 94, 60) * millimeter, "radius" : 3.75 * millimeter });
    coneOp(context, A0 + "s8", vector(-30, 94, 60) * millimeter, vector(-30, 96, 60) * millimeter, 3.75, 3.5);
    fCylinder(context, A0 + "s9", { "bottomCenter" : vector(-30, 96, 60) * millimeter, "topCenter" : vector(-30, 96.5, 60) * millimeter, "radius" : 3.75 * millimeter });
    coneOp(context, A0 + "s10", vector(-30, 96.5, 60) * millimeter, vector(-30, 98.5, 60) * millimeter, 3.75, 3.5);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkBlendeEingangHiV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkBlendeEingangHiV8x14_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-30, 99.5, 60) * millimeter, "topCenter" : vector(-30, 85.5, 60) * millimeter, "radius" : 2.6 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(-10, 87.5, 40) * millimeter, "topCenter" : vector(-10, 81.5, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(-10, 87.5, 80) * millimeter, "topCenter" : vector(-10, 81.5, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(-50, 87.5, 40) * millimeter, "topCenter" : vector(-50, 81.5, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(-50, 87.5, 80) * millimeter, "topCenter" : vector(-50, 81.5, 80) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkBlendeEingangHiV8x14_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "pkBlendeEingangHiV8x14_a2";
    fCuboid(context, A2 + "s0", { "corner1" : vector(-38, 63, 53) * millimeter, "corner2" : vector(-23, 80.31, 67) * millimeter });
    fCylinder(context, A2 + "s1", { "bottomCenter" : vector(-38, 70, 60) * millimeter, "topCenter" : vector(-52, 70, 60) * millimeter, "radius" : 5 * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "pkBlendeEingangHiV8x14_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), "Blende Eingang hi (O2) (8x14, Winkeltülle)", color(0.35, 0.62, 0.45));
}

function pk_pkBlendeEingangLoV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkBlendeEingangLoV8x14_a0";
    pgOp(context, A0 + "s0", vector(30, 82.5, 60) * millimeter, vector(-1, 0, 0), vector(0, 0, 1), [[25, 21], [24.923, 21.78], [24.696, 22.531], [24.326, 23.222], [23.828, 23.828], [23.222, 24.326], [22.531, 24.696], [21.78, 24.923], [21, 25], [-21, 25], [-21.78, 24.923], [-22.531, 24.696], [-23.222, 24.326], [-23.828, 23.828], [-24.326, 23.222], [-24.696, 22.531], [-24.923, 21.78], [-25, 21], [-25, -21], [-24.923, -21.78], [-24.696, -22.531], [-24.326, -23.222], [-23.828, -23.828], [-23.222, -24.326], [-22.531, -24.696], [-21.78, -24.923], [-21, -25], [21, -25], [21.78, -24.923], [22.531, -24.696], [23.222, -24.326], [23.828, -23.828], [24.326, -23.222], [24.696, -22.531], [24.923, -21.78], [25, -21]], 4);
    pgOp(context, A0 + "s1", vector(30, 80.3, 60) * millimeter, vector(-1, 0, 0), vector(0, 0, 1), [[14.7, 12], [14.648, 12.527], [14.494, 13.033], [14.245, 13.5], [13.909, 13.909], [13.5, 14.245], [13.033, 14.494], [12.527, 14.648], [12, 14.7], [-12, 14.7], [-12.527, 14.648], [-13.033, 14.494], [-13.5, 14.245], [-13.909, 13.909], [-14.245, 13.5], [-14.494, 13.033], [-14.648, 12.527], [-14.7, 12], [-14.7, -12], [-14.648, -12.527], [-14.494, -13.033], [-14.245, -13.5], [-13.909, -13.909], [-13.5, -14.245], [-13.033, -14.494], [-12.527, -14.648], [-12, -14.7], [12, -14.7], [12.527, -14.648], [13.033, -14.494], [13.5, -14.245], [13.909, -13.909], [14.245, -13.5], [14.494, -13.033], [14.648, -12.527], [14.7, -12]], 2.21);
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(30, 86, 60) * millimeter, "topCenter" : vector(30, 102.7, 60) * millimeter, "radius" : 11.25 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(30, 89.5, 60) * millimeter, "topCenter" : vector(30, 90.3, 60) * millimeter, "radius" : 12 * millimeter });
    coneOp(context, A0 + "s4", vector(30, 90.3, 60) * millimeter, vector(30, 92.8, 60) * millimeter, 12, 11.25);
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(30, 92.8, 60) * millimeter, "topCenter" : vector(30, 93.6, 60) * millimeter, "radius" : 12 * millimeter });
    coneOp(context, A0 + "s6", vector(30, 93.6, 60) * millimeter, vector(30, 96.1, 60) * millimeter, 12, 11.25);
    fCylinder(context, A0 + "s7", { "bottomCenter" : vector(30, 96.1, 60) * millimeter, "topCenter" : vector(30, 96.9, 60) * millimeter, "radius" : 12 * millimeter });
    coneOp(context, A0 + "s8", vector(30, 96.9, 60) * millimeter, vector(30, 99.4, 60) * millimeter, 12, 11.25);
    fCylinder(context, A0 + "s9", { "bottomCenter" : vector(30, 99.4, 60) * millimeter, "topCenter" : vector(30, 100.2, 60) * millimeter, "radius" : 12 * millimeter });
    coneOp(context, A0 + "s10", vector(30, 100.2, 60) * millimeter, vector(30, 102.7, 60) * millimeter, 12, 11.25);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkBlendeEingangLoV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkBlendeEingangLoV8x14_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(30, 103.7, 60) * millimeter, "topCenter" : vector(30, 85.5, 60) * millimeter, "radius" : 10.2 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(50, 87.5, 40) * millimeter, "topCenter" : vector(50, 81.5, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(50, 87.5, 80) * millimeter, "topCenter" : vector(50, 81.5, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(10, 87.5, 40) * millimeter, "topCenter" : vector(10, 81.5, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(10, 87.5, 80) * millimeter, "topCenter" : vector(10, 81.5, 80) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkBlendeEingangLoV8x14_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "pkBlendeEingangLoV8x14_a2";
    fCuboid(context, A2 + "s0", { "corner1" : vector(23, 63, 53) * millimeter, "corner2" : vector(38, 80.31, 67) * millimeter });
    fCylinder(context, A2 + "s1", { "bottomCenter" : vector(38, 70, 60) * millimeter, "topCenter" : vector(52, 70, 60) * millimeter, "radius" : 5 * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "pkBlendeEingangLoV8x14_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), "Blende Eingang lo (CPAP) (8x14, Winkeltülle)", color(0.35, 0.62, 0.45));
}

function pk_pkBlendeAblassLoV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkBlendeAblassLoV8x14_a0";
    pgOp(context, A0 + "s0", vector(85, 82.5, 100) * millimeter, vector(-1, 0, 0), vector(0, 0, 1), [[25, 21], [24.923, 21.78], [24.696, 22.531], [24.326, 23.222], [23.828, 23.828], [23.222, 24.326], [22.531, 24.696], [21.78, 24.923], [21, 25], [-21, 25], [-21.78, 24.923], [-22.531, 24.696], [-23.222, 24.326], [-23.828, 23.828], [-24.326, 23.222], [-24.696, 22.531], [-24.923, 21.78], [-25, 21], [-25, -21], [-24.923, -21.78], [-24.696, -22.531], [-24.326, -23.222], [-23.828, -23.828], [-23.222, -24.326], [-22.531, -24.696], [-21.78, -24.923], [-21, -25], [21, -25], [21.78, -24.923], [22.531, -24.696], [23.222, -24.326], [23.828, -23.828], [24.326, -23.222], [24.696, -22.531], [24.923, -21.78], [25, -21]], 4);
    pgOp(context, A0 + "s1", vector(85, 80.3, 100) * millimeter, vector(-1, 0, 0), vector(0, 0, 1), [[14.7, 12], [14.648, 12.527], [14.494, 13.033], [14.245, 13.5], [13.909, 13.909], [13.5, 14.245], [13.033, 14.494], [12.527, 14.648], [12, 14.7], [-12, 14.7], [-12.527, 14.648], [-13.033, 14.494], [-13.5, 14.245], [-13.909, 13.909], [-14.245, 13.5], [-14.494, 13.033], [-14.648, 12.527], [-14.7, 12], [-14.7, -12], [-14.648, -12.527], [-14.494, -13.033], [-14.245, -13.5], [-13.909, -13.909], [-13.5, -14.245], [-13.033, -14.494], [-12.527, -14.648], [-12, -14.7], [12, -14.7], [12.527, -14.648], [13.033, -14.494], [13.5, -14.245], [13.909, -13.909], [14.245, -13.5], [14.494, -13.033], [14.648, -12.527], [14.7, -12]], 2.21);
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(85, 86, 100) * millimeter, "topCenter" : vector(85, 99.9, 100) * millimeter, "radius" : 5 * millimeter });
    coneOp(context, A0 + "s3", vector(85, 99.9, 100) * millimeter, vector(85, 100.5, 100) * millimeter, 5, 4.4);
    coneOp(context, A0 + "s4", vector(85, 86.2, 100) * millimeter, vector(85, 88.5, 100) * millimeter, 7.3, 5);
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(85, 80.8, 100) * millimeter, "topCenter" : vector(85, 66.9, 100) * millimeter, "radius" : 5 * millimeter });
    coneOp(context, A0 + "s6", vector(85, 66.9, 100) * millimeter, vector(85, 66.3, 100) * millimeter, 5, 4.4);
    coneOp(context, A0 + "s7", vector(85, 80.6, 100) * millimeter, vector(85, 78.3, 100) * millimeter, 7.3, 5);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkBlendeAblassLoV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkBlendeAblassLoV8x14_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(85, 86, 100) * millimeter, "topCenter" : vector(85, 65.3, 100) * millimeter, "radius" : 3.75 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(85, 101.5, 100) * millimeter, "topCenter" : vector(85, 85.5, 100) * millimeter, "radius" : 3.75 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(105, 87.5, 80) * millimeter, "topCenter" : vector(105, 81.5, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(105, 87.5, 120) * millimeter, "topCenter" : vector(105, 81.5, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(65, 87.5, 80) * millimeter, "topCenter" : vector(65, 81.5, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o5", { "bottomCenter" : vector(65, 87.5, 120) * millimeter, "topCenter" : vector(65, 81.5, 120) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkBlendeAblassLoV8x14_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Blende Ablass lo (innen 8x14)", color(0.35, 0.62, 0.45));
}

function pk_pkBlendePatient(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkBlendePatient_a0";
    pgOp(context, A0 + "s0", vector(85, -82.5, 120) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[25, 21], [24.923, 21.78], [24.696, 22.531], [24.326, 23.222], [23.828, 23.828], [23.222, 24.326], [22.531, 24.696], [21.78, 24.923], [21, 25], [-21, 25], [-21.78, 24.923], [-22.531, 24.696], [-23.222, 24.326], [-23.828, 23.828], [-24.326, 23.222], [-24.696, 22.531], [-24.923, 21.78], [-25, 21], [-25, -21], [-24.923, -21.78], [-24.696, -22.531], [-24.326, -23.222], [-23.828, -23.828], [-23.222, -24.326], [-22.531, -24.696], [-21.78, -24.923], [-21, -25], [21, -25], [21.78, -24.923], [22.531, -24.696], [23.222, -24.326], [23.828, -23.828], [24.326, -23.222], [24.696, -22.531], [24.923, -21.78], [25, -21]], 4);
    pgOp(context, A0 + "s1", vector(85, -80.3, 120) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[14.7, 12], [14.648, 12.527], [14.494, 13.033], [14.245, 13.5], [13.909, 13.909], [13.5, 14.245], [13.033, 14.494], [12.527, 14.648], [12, 14.7], [-12, 14.7], [-12.527, 14.648], [-13.033, 14.494], [-13.5, 14.245], [-13.909, 13.909], [-14.245, 13.5], [-14.494, 13.033], [-14.648, 12.527], [-14.7, 12], [-14.7, -12], [-14.648, -12.527], [-14.494, -13.033], [-14.245, -13.5], [-13.909, -13.909], [-13.5, -14.245], [-13.033, -14.494], [-12.527, -14.648], [-12, -14.7], [12, -14.7], [12.527, -14.648], [13.033, -14.494], [13.5, -14.245], [13.909, -13.909], [14.245, -13.5], [14.494, -13.033], [14.648, -12.527], [14.7, -12]], 2.21);
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(85, -86, 120) * millimeter, "topCenter" : vector(85, -102.7, 120) * millimeter, "radius" : 11.25 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(85, -89.5, 120) * millimeter, "topCenter" : vector(85, -90.3, 120) * millimeter, "radius" : 12 * millimeter });
    coneOp(context, A0 + "s4", vector(85, -90.3, 120) * millimeter, vector(85, -92.8, 120) * millimeter, 12, 11.25);
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(85, -92.8, 120) * millimeter, "topCenter" : vector(85, -93.6, 120) * millimeter, "radius" : 12 * millimeter });
    coneOp(context, A0 + "s6", vector(85, -93.6, 120) * millimeter, vector(85, -96.1, 120) * millimeter, 12, 11.25);
    fCylinder(context, A0 + "s7", { "bottomCenter" : vector(85, -96.1, 120) * millimeter, "topCenter" : vector(85, -96.9, 120) * millimeter, "radius" : 12 * millimeter });
    coneOp(context, A0 + "s8", vector(85, -96.9, 120) * millimeter, vector(85, -99.4, 120) * millimeter, 12, 11.25);
    fCylinder(context, A0 + "s9", { "bottomCenter" : vector(85, -99.4, 120) * millimeter, "topCenter" : vector(85, -100.2, 120) * millimeter, "radius" : 12 * millimeter });
    coneOp(context, A0 + "s10", vector(85, -100.2, 120) * millimeter, vector(85, -102.7, 120) * millimeter, 12, 11.25);
    fCylinder(context, A0 + "s11", { "bottomCenter" : vector(85, -80.8, 120) * millimeter, "topCenter" : vector(85, -68.8, 120) * millimeter, "radius" : 4 * millimeter });
    coneOp(context, A0 + "s12", vector(85, -68.8, 120) * millimeter, vector(85, -68.3, 120) * millimeter, 4, 3.5);
    coneOp(context, A0 + "s13", vector(85, -80.6, 120) * millimeter, vector(85, -78.3, 120) * millimeter, 6.3, 4);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkBlendePatient_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkBlendePatient_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(85, -87, 120) * millimeter, "topCenter" : vector(85, -67.3, 120) * millimeter, "radius" : 3 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(85, -103.7, 120) * millimeter, "topCenter" : vector(85, -86.5, 120) * millimeter, "radius" : 10.2 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(65, -87.5, 100) * millimeter, "topCenter" : vector(65, -81.5, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(65, -87.5, 140) * millimeter, "topCenter" : vector(65, -81.5, 140) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(105, -87.5, 100) * millimeter, "topCenter" : vector(105, -81.5, 100) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o5", { "bottomCenter" : vector(105, -87.5, 140) * millimeter, "topCenter" : vector(105, -81.5, 140) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkBlendePatient_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Blende Ausgang Patient (innen 6/12)", color(0.35, 0.62, 0.45));
}

function pk_pkSplitterHiV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkSplitterHiV8x14_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-119.5, -49, 30.5) * millimeter, "corner2" : vector(-98.5, -35, 93.5) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-98.5, -42, 86.5) * millimeter, "topCenter" : vector(-84.5, -42, 86.5) * millimeter, "radius" : 5 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-98.5, -42, 37.5) * millimeter, "topCenter" : vector(-84.5, -42, 37.5) * millimeter, "radius" : 5 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(-112.5, -35, 60) * millimeter, "topCenter" : vector(-112.5, -21, 60) * millimeter, "radius" : 5 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkSplitterHiV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Splitter hi außen (8x14)", color(0.55, 0.55, 0.85));
}

function pk_pkWAblassHiV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkWAblassHiV8x14_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-21.5, -49, 68) * millimeter, "corner2" : vector(-0.5, -35, 93.5) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-21.5, -42, 86.5) * millimeter, "topCenter" : vector(-35.5, -42, 86.5) * millimeter, "radius" : 5 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-7.5, -35, 75) * millimeter, "topCenter" : vector(-7.5, -21, 75) * millimeter, "radius" : 5 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkWAblassHiV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Ablass-Winkel hi innen (8x14)", color(0.55, 0.55, 0.85));
}

function pk_pkWZufuhrHiV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkWZufuhrHiV8x14_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-21.5, -64, 30.5) * millimeter, "corner2" : vector(-0.5, -35, 44.5) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-21.5, -42, 37.5) * millimeter, "topCenter" : vector(-35.5, -42, 37.5) * millimeter, "radius" : 5 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-7.5, -57, 44.5) * millimeter, "topCenter" : vector(-7.5, -57, 58.5) * millimeter, "radius" : 5 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkWZufuhrHiV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Zufuhr-Winkel hi innen (8x14)", color(0.55, 0.55, 0.85));
}

function pk_pkReduziererHi(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkReduziererHi_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-7.5, -57, 84) * millimeter, "topCenter" : vector(-7.5, -57, 90) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-7.5, -57, 84) * millimeter, "topCenter" : vector(-7.5, -57, 70) * millimeter, "radius" : 5 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-7.5, -57, 90) * millimeter, "topCenter" : vector(-7.5, -57, 102) * millimeter, "radius" : 4 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkReduziererHi_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Reduzierstück 8/14 -> 6/12 hi", color(0.55, 0.55, 0.85));
}

function pk_pkSplitterLoV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkSplitterLoV8x14_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(98.5, -49, 30.5) * millimeter, "corner2" : vector(119.5, -35, 93.5) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(98.5, -42, 86.5) * millimeter, "topCenter" : vector(84.5, -42, 86.5) * millimeter, "radius" : 5 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(98.5, -42, 37.5) * millimeter, "topCenter" : vector(84.5, -42, 37.5) * millimeter, "radius" : 5 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(112.5, -35, 60) * millimeter, "topCenter" : vector(112.5, -21, 60) * millimeter, "radius" : 5 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkSplitterLoV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Splitter lo außen (8x14)", color(0.55, 0.55, 0.85));
}

function pk_pkWAblassLoV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkWAblassLoV8x14_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(0.5, -49, 68) * millimeter, "corner2" : vector(21.5, -35, 93.5) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(21.5, -42, 86.5) * millimeter, "topCenter" : vector(35.5, -42, 86.5) * millimeter, "radius" : 5 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(7.5, -35, 75) * millimeter, "topCenter" : vector(7.5, -21, 75) * millimeter, "radius" : 5 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkWAblassLoV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Ablass-Winkel lo innen (8x14)", color(0.55, 0.55, 0.85));
}

function pk_pkWZufuhrLoV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkWZufuhrLoV8x14_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(0.5, -64, 30.5) * millimeter, "corner2" : vector(21.5, -35, 44.5) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(21.5, -42, 37.5) * millimeter, "topCenter" : vector(35.5, -42, 37.5) * millimeter, "radius" : 5 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(7.5, -57, 44.5) * millimeter, "topCenter" : vector(7.5, -57, 58.5) * millimeter, "radius" : 5 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkWZufuhrLoV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Zufuhr-Winkel lo innen (8x14)", color(0.55, 0.55, 0.85));
}

function pk_pkReduziererLo(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkReduziererLo_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(7.5, -57, 84) * millimeter, "topCenter" : vector(7.5, -57, 90) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(7.5, -57, 84) * millimeter, "topCenter" : vector(7.5, -57, 70) * millimeter, "radius" : 5 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(7.5, -57, 90) * millimeter, "topCenter" : vector(7.5, -57, 102) * millimeter, "radius" : 4 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkReduziererLo_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Reduzierstück 8/14 -> 6/12 lo", color(0.55, 0.55, 0.85));
}

function pk_pkSchlauchEingangHiV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkSchlauchEingangHiV8x14_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-38, 70, 60) * millimeter, "topCenter" : vector(-85.1, 70, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-83.901, 70.031, 60) * millimeter, "topCenter" : vector(-88.026, 69.815, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-86.834, 69.94, 60) * millimeter, "topCenter" : vector(-90.914, 69.294, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(-89.742, 69.543, 60) * millimeter, "topCenter" : vector(-93.732, 68.474, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(-92.592, 68.845, 60) * millimeter, "topCenter" : vector(-96.449, 67.364, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(-95.354, 67.852, 60) * millimeter, "topCenter" : vector(-99.035, 65.976, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s6", { "bottomCenter" : vector(-97.997, 66.575, 60) * millimeter, "topCenter" : vector(-101.461, 64.326, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s7", { "bottomCenter" : vector(-100.492, 65.03, 60) * millimeter, "topCenter" : vector(-103.702, 62.43, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s8", { "bottomCenter" : vector(-102.811, 63.232, 60) * millimeter, "topCenter" : vector(-105.732, 60.311, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s9", { "bottomCenter" : vector(-104.93, 61.202, 60) * millimeter, "topCenter" : vector(-107.53, 57.992, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s10", { "bottomCenter" : vector(-106.826, 58.961, 60) * millimeter, "topCenter" : vector(-109.075, 55.497, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s11", { "bottomCenter" : vector(-108.476, 56.535, 60) * millimeter, "topCenter" : vector(-110.352, 52.854, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s12", { "bottomCenter" : vector(-109.864, 53.949, 60) * millimeter, "topCenter" : vector(-111.345, 50.092, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s13", { "bottomCenter" : vector(-110.974, 51.232, 60) * millimeter, "topCenter" : vector(-112.043, 47.242, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s14", { "bottomCenter" : vector(-111.794, 48.414, 60) * millimeter, "topCenter" : vector(-112.44, 44.334, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s15", { "bottomCenter" : vector(-112.315, 45.526, 60) * millimeter, "topCenter" : vector(-112.531, 41.401, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s16", { "bottomCenter" : vector(-112.5, 42.6, 60) * millimeter, "topCenter" : vector(-112.5, -35, 60) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkSchlauchEingangHiV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch Eingang hi (8/14, R 28, 167 mm)", color(0.95, 0.62, 0.25));
}

function pk_pkSchlauchQvHiObenV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkSchlauchQvHiObenV8x14_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-21.5, -42, 86.5) * millimeter, "topCenter" : vector(-98.5, -42, 86.5) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkSchlauchQvHiObenV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch QV hi oben (8/14, R 28, 77 mm)", color(0.95, 0.62, 0.25));
}

function pk_pkSchlauchQvHiUntenV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkSchlauchQvHiUntenV8x14_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-21.5, -42, 37.5) * millimeter, "topCenter" : vector(-98.5, -42, 37.5) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkSchlauchQvHiUntenV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch QV hi unten (8/14, R 28, 77 mm)", color(0.95, 0.62, 0.25));
}

function pk_pkSchlauchAblassHiV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkSchlauchAblassHiV8x14_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-7.5, -35, 75) * millimeter, "topCenter" : vector(-7.5, -16.057, 75) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-7.5, -17.256, 74.972) * millimeter, "topCenter" : vector(-7.5, -13.413, 75.154) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-7.5, -14.606, 75.04) * millimeter, "topCenter" : vector(-7.5, -10.797, 75.585) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(-7.5, -11.98, 75.387) * millimeter, "topCenter" : vector(-7.5, 7.116, 79.043) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(-7.47, 5.939, 78.812) * millimeter, "topCenter" : vector(-7.673, 9.913, 79.615) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(-7.553, 8.747, 79.367) * millimeter, "topCenter" : vector(-8.161, 12.665, 80.242) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s6", { "bottomCenter" : vector(-7.922, 11.521, 79.974) * millimeter, "topCenter" : vector(-8.928, 15.341, 80.913) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s7", { "bottomCenter" : vector(-8.573, 14.232, 80.628) * millimeter, "topCenter" : vector(-9.966, 17.914, 81.62) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s8", { "bottomCenter" : vector(-9.5, 16.852, 81.321) * millimeter, "topCenter" : vector(-11.265, 20.358, 82.357) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s9", { "bottomCenter" : vector(-10.691, 19.353, 82.046) * millimeter, "topCenter" : vector(-12.811, 22.646, 83.114) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s10", { "bottomCenter" : vector(-12.136, 21.709, 82.795) * millimeter, "topCenter" : vector(-14.588, 24.756, 83.885) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s11", { "bottomCenter" : vector(-13.818, 23.896, 83.561) * millimeter, "topCenter" : vector(-16.578, 26.664, 84.661) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s12", { "bottomCenter" : vector(-15.721, 25.891, 84.336) * millimeter, "topCenter" : vector(-18.758, 28.351, 85.434) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s13", { "bottomCenter" : vector(-17.824, 27.673, 85.111) * millimeter, "topCenter" : vector(-21.108, 29.8, 86.197) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s14", { "bottomCenter" : vector(-20.106, 29.224, 85.879) * millimeter, "topCenter" : vector(-23.602, 30.995, 86.94) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s15", { "bottomCenter" : vector(-22.543, 30.527, 86.632) * millimeter, "topCenter" : vector(-26.214, 31.923, 87.657) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s16", { "bottomCenter" : vector(-25.109, 31.568, 87.361) * millimeter, "topCenter" : vector(-28.917, 32.576, 88.341) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s17", { "bottomCenter" : vector(-27.777, 32.337, 88.059) * millimeter, "topCenter" : vector(-31.684, 32.946, 88.983) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s18", { "bottomCenter" : vector(-30.521, 32.826, 88.719) * millimeter, "topCenter" : vector(-34.484, 33.03, 89.577) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s19", { "bottomCenter" : vector(-33.31, 33, 89.329) * millimeter, "topCenter" : vector(-58.166, 33, 94.46) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s20", { "bottomCenter" : vector(-56.991, 32.969, 94.218) * millimeter, "topCenter" : vector(-61.031, 33.185, 95.052) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s21", { "bottomCenter" : vector(-59.864, 33.06, 94.811) * millimeter, "topCenter" : vector(-63.86, 33.706, 95.636) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s22", { "bottomCenter" : vector(-62.712, 33.457, 95.399) * millimeter, "topCenter" : vector(-66.62, 34.526, 96.205) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s23", { "bottomCenter" : vector(-65.503, 34.155, 95.975) * millimeter, "topCenter" : vector(-69.28, 35.636, 96.755) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s24", { "bottomCenter" : vector(-68.208, 35.148, 96.533) * millimeter, "topCenter" : vector(-71.813, 37.024, 97.277) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s25", { "bottomCenter" : vector(-70.796, 36.425, 97.068) * millimeter, "topCenter" : vector(-74.189, 38.674, 97.768) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s26", { "bottomCenter" : vector(-73.24, 37.97, 97.572) * millimeter, "topCenter" : vector(-76.384, 40.57, 98.221) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s27", { "bottomCenter" : vector(-75.511, 39.768, 98.041) * millimeter, "topCenter" : vector(-78.372, 42.689, 98.632) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s28", { "bottomCenter" : vector(-77.587, 41.798, 98.47) * millimeter, "topCenter" : vector(-80.133, 45.008, 98.995) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s29", { "bottomCenter" : vector(-79.443, 44.039, 98.853) * millimeter, "topCenter" : vector(-81.646, 47.503, 99.308) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s30", { "bottomCenter" : vector(-81.059, 46.465, 99.186) * millimeter, "topCenter" : vector(-82.896, 50.146, 99.566) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s31", { "bottomCenter" : vector(-82.419, 49.051, 99.467) * millimeter, "topCenter" : vector(-83.868, 52.908, 99.766) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s32", { "bottomCenter" : vector(-83.506, 51.768, 99.692) * millimeter, "topCenter" : vector(-84.553, 55.758, 99.908) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s33", { "bottomCenter" : vector(-84.309, 54.586, 99.857) * millimeter, "topCenter" : vector(-84.942, 58.666, 99.988) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s34", { "bottomCenter" : vector(-84.819, 57.474, 99.963) * millimeter, "topCenter" : vector(-85.031, 61.599, 100.006) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s35", { "bottomCenter" : vector(-85, 60.4, 100) * millimeter, "topCenter" : vector(-85, 80.3, 100) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkSchlauchAblassHiV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch Ablass hi (8/14, R 28, 172 mm)", color(0.95, 0.62, 0.25));
}

function pk_pkSchlauchSteigleitungHi814V8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkSchlauchSteigleitungHi814V8x14_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-7.5, -57, 44.5) * millimeter, "topCenter" : vector(-7.5, -57, 84) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkSchlauchSteigleitungHi814V8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch Steigleitung hi 8/14 (8/14, R 28, 40 mm)", color(0.95, 0.62, 0.25));
}

function pk_pkSchlauchSteigleitungHi612V8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkSchlauchSteigleitungHi612V8x14_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-7.5, -57, 90) * millimeter, "topCenter" : vector(-7.5, -57, 107.6) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-7.469, -57.005, 106.401) * millimeter, "topCenter" : vector(-7.661, -56.973, 110.108) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-7.537, -56.994, 108.916) * millimeter, "topCenter" : vector(-8.11, -56.898, 112.582) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(-7.864, -56.939, 111.41) * millimeter, "topCenter" : vector(-8.812, -56.781, 114.996) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(-8.447, -56.842, 113.856) * millimeter, "topCenter" : vector(-9.759, -56.624, 117.322) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(-9.278, -56.704, 116.227) * millimeter, "topCenter" : vector(-10.94, -56.427, 119.535) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s6", { "bottomCenter" : vector(-10.349, -56.525, 118.497) * millimeter, "topCenter" : vector(-12.344, -56.193, 121.61) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s7", { "bottomCenter" : vector(-11.649, -56.309, 120.641) * millimeter, "topCenter" : vector(-13.953, -55.924, 123.525) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s8", { "bottomCenter" : vector(-13.162, -56.056, 122.635) * millimeter, "topCenter" : vector(-15.751, -55.625, 125.26) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s9", { "bottomCenter" : vector(-14.873, -55.771, 124.458) * millimeter, "topCenter" : vector(-17.718, -55.297, 126.794) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s10", { "bottomCenter" : vector(-16.762, -55.456, 126.09) * millimeter, "topCenter" : vector(-19.833, -54.944, 128.111) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s11", { "bottomCenter" : vector(-18.809, -55.115, 127.512) * millimeter, "topCenter" : vector(-22.072, -54.571, 129.197) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s12", { "bottomCenter" : vector(-20.992, -54.751, 128.71) * millimeter, "topCenter" : vector(-24.41, -54.182, 130.04) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s13", { "bottomCenter" : vector(-23.286, -54.369, 129.67) * millimeter, "topCenter" : vector(-26.823, -53.779, 130.631) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s14", { "bottomCenter" : vector(-25.667, -53.972, 130.382) * millimeter, "topCenter" : vector(-29.283, -53.369, 130.962) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s15", { "bottomCenter" : vector(-28.108, -53.565, 130.837) * millimeter, "topCenter" : vector(-31.764, -52.956, 131.031) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s16", { "bottomCenter" : vector(-30.582, -53.153, 131) * millimeter, "topCenter" : vector(-33.133, -52.728, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s17", { "bottomCenter" : vector(-31.945, -52.901, 131) * millimeter, "topCenter" : vector(-35.102, -52.508, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s18", { "bottomCenter" : vector(-33.907, -52.607, 131) * millimeter, "topCenter" : vector(-37.086, -52.475, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s19", { "bottomCenter" : vector(-35.886, -52.5, 131) * millimeter, "topCenter" : vector(-46, -52.5, 131) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkSchlauchSteigleitungHi612V8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch Steigleitung hi 6/12 (6/12, R 24, 70 mm)", color(0.45, 0.68, 0.92));
}

function pk_pkSchlauchEingangLoV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkSchlauchEingangLoV8x14_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(38, 70, 60) * millimeter, "topCenter" : vector(85.1, 70, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(83.901, 70.031, 60) * millimeter, "topCenter" : vector(88.026, 69.815, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(86.834, 69.94, 60) * millimeter, "topCenter" : vector(90.914, 69.294, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(89.742, 69.543, 60) * millimeter, "topCenter" : vector(93.732, 68.474, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(92.592, 68.845, 60) * millimeter, "topCenter" : vector(96.449, 67.364, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(95.354, 67.852, 60) * millimeter, "topCenter" : vector(99.035, 65.976, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s6", { "bottomCenter" : vector(97.997, 66.575, 60) * millimeter, "topCenter" : vector(101.461, 64.326, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s7", { "bottomCenter" : vector(100.492, 65.03, 60) * millimeter, "topCenter" : vector(103.702, 62.43, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s8", { "bottomCenter" : vector(102.811, 63.232, 60) * millimeter, "topCenter" : vector(105.732, 60.311, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s9", { "bottomCenter" : vector(104.93, 61.202, 60) * millimeter, "topCenter" : vector(107.53, 57.992, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s10", { "bottomCenter" : vector(106.826, 58.961, 60) * millimeter, "topCenter" : vector(109.075, 55.497, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s11", { "bottomCenter" : vector(108.476, 56.535, 60) * millimeter, "topCenter" : vector(110.352, 52.854, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s12", { "bottomCenter" : vector(109.864, 53.949, 60) * millimeter, "topCenter" : vector(111.345, 50.092, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s13", { "bottomCenter" : vector(110.974, 51.232, 60) * millimeter, "topCenter" : vector(112.043, 47.242, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s14", { "bottomCenter" : vector(111.794, 48.414, 60) * millimeter, "topCenter" : vector(112.44, 44.334, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s15", { "bottomCenter" : vector(112.315, 45.526, 60) * millimeter, "topCenter" : vector(112.531, 41.401, 60) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s16", { "bottomCenter" : vector(112.5, 42.6, 60) * millimeter, "topCenter" : vector(112.5, -35, 60) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkSchlauchEingangLoV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch Eingang lo (8/14, R 28, 167 mm)", color(0.95, 0.62, 0.25));
}

function pk_pkSchlauchQvLoObenV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkSchlauchQvLoObenV8x14_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(21.5, -42, 86.5) * millimeter, "topCenter" : vector(98.5, -42, 86.5) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkSchlauchQvLoObenV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch QV lo oben (8/14, R 28, 77 mm)", color(0.95, 0.62, 0.25));
}

function pk_pkSchlauchQvLoUntenV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkSchlauchQvLoUntenV8x14_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(21.5, -42, 37.5) * millimeter, "topCenter" : vector(98.5, -42, 37.5) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkSchlauchQvLoUntenV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch QV lo unten (8/14, R 28, 77 mm)", color(0.95, 0.62, 0.25));
}

function pk_pkSchlauchAblassLoV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkSchlauchAblassLoV8x14_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(7.5, -35, 75) * millimeter, "topCenter" : vector(7.5, -16.057, 75) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(7.5, -17.256, 74.972) * millimeter, "topCenter" : vector(7.5, -13.413, 75.154) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(7.5, -14.606, 75.04) * millimeter, "topCenter" : vector(7.5, -10.797, 75.585) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(7.5, -11.98, 75.387) * millimeter, "topCenter" : vector(7.5, 7.116, 79.043) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(7.47, 5.939, 78.812) * millimeter, "topCenter" : vector(7.673, 9.913, 79.615) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(7.553, 8.747, 79.367) * millimeter, "topCenter" : vector(8.161, 12.665, 80.242) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s6", { "bottomCenter" : vector(7.922, 11.521, 79.974) * millimeter, "topCenter" : vector(8.928, 15.341, 80.913) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s7", { "bottomCenter" : vector(8.573, 14.232, 80.628) * millimeter, "topCenter" : vector(9.966, 17.914, 81.62) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s8", { "bottomCenter" : vector(9.5, 16.852, 81.321) * millimeter, "topCenter" : vector(11.265, 20.358, 82.357) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s9", { "bottomCenter" : vector(10.691, 19.353, 82.046) * millimeter, "topCenter" : vector(12.811, 22.646, 83.114) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s10", { "bottomCenter" : vector(12.136, 21.709, 82.795) * millimeter, "topCenter" : vector(14.588, 24.756, 83.885) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s11", { "bottomCenter" : vector(13.818, 23.896, 83.561) * millimeter, "topCenter" : vector(16.578, 26.664, 84.661) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s12", { "bottomCenter" : vector(15.721, 25.891, 84.336) * millimeter, "topCenter" : vector(18.758, 28.351, 85.434) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s13", { "bottomCenter" : vector(17.824, 27.673, 85.111) * millimeter, "topCenter" : vector(21.108, 29.8, 86.197) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s14", { "bottomCenter" : vector(20.106, 29.224, 85.879) * millimeter, "topCenter" : vector(23.602, 30.995, 86.94) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s15", { "bottomCenter" : vector(22.543, 30.527, 86.632) * millimeter, "topCenter" : vector(26.214, 31.923, 87.657) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s16", { "bottomCenter" : vector(25.109, 31.568, 87.361) * millimeter, "topCenter" : vector(28.917, 32.576, 88.341) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s17", { "bottomCenter" : vector(27.777, 32.337, 88.059) * millimeter, "topCenter" : vector(31.684, 32.946, 88.983) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s18", { "bottomCenter" : vector(30.521, 32.826, 88.719) * millimeter, "topCenter" : vector(34.484, 33.03, 89.577) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s19", { "bottomCenter" : vector(33.31, 33, 89.329) * millimeter, "topCenter" : vector(58.166, 33, 94.46) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s20", { "bottomCenter" : vector(56.991, 32.969, 94.218) * millimeter, "topCenter" : vector(61.031, 33.185, 95.052) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s21", { "bottomCenter" : vector(59.864, 33.06, 94.811) * millimeter, "topCenter" : vector(63.86, 33.706, 95.636) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s22", { "bottomCenter" : vector(62.712, 33.457, 95.399) * millimeter, "topCenter" : vector(66.62, 34.526, 96.205) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s23", { "bottomCenter" : vector(65.503, 34.155, 95.975) * millimeter, "topCenter" : vector(69.28, 35.636, 96.755) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s24", { "bottomCenter" : vector(68.208, 35.148, 96.533) * millimeter, "topCenter" : vector(71.813, 37.024, 97.277) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s25", { "bottomCenter" : vector(70.796, 36.425, 97.068) * millimeter, "topCenter" : vector(74.189, 38.674, 97.768) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s26", { "bottomCenter" : vector(73.24, 37.97, 97.572) * millimeter, "topCenter" : vector(76.384, 40.57, 98.221) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s27", { "bottomCenter" : vector(75.511, 39.768, 98.041) * millimeter, "topCenter" : vector(78.372, 42.689, 98.632) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s28", { "bottomCenter" : vector(77.587, 41.798, 98.47) * millimeter, "topCenter" : vector(80.133, 45.008, 98.995) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s29", { "bottomCenter" : vector(79.443, 44.039, 98.853) * millimeter, "topCenter" : vector(81.646, 47.503, 99.308) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s30", { "bottomCenter" : vector(81.059, 46.465, 99.186) * millimeter, "topCenter" : vector(82.896, 50.146, 99.566) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s31", { "bottomCenter" : vector(82.419, 49.051, 99.467) * millimeter, "topCenter" : vector(83.868, 52.908, 99.766) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s32", { "bottomCenter" : vector(83.506, 51.768, 99.692) * millimeter, "topCenter" : vector(84.553, 55.758, 99.908) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s33", { "bottomCenter" : vector(84.309, 54.586, 99.857) * millimeter, "topCenter" : vector(84.942, 58.666, 99.988) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s34", { "bottomCenter" : vector(84.819, 57.474, 99.963) * millimeter, "topCenter" : vector(85.031, 61.599, 100.006) * millimeter, "radius" : 7 * millimeter });
    fCylinder(context, A0 + "s35", { "bottomCenter" : vector(85, 60.4, 100) * millimeter, "topCenter" : vector(85, 80.3, 100) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkSchlauchAblassLoV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch Ablass lo (8/14, R 28, 172 mm)", color(0.95, 0.62, 0.25));
}

function pk_pkSchlauchSteigleitungLo814V8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkSchlauchSteigleitungLo814V8x14_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(7.5, -57, 44.5) * millimeter, "topCenter" : vector(7.5, -57, 84) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkSchlauchSteigleitungLo814V8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch Steigleitung lo 8/14 (8/14, R 28, 40 mm)", color(0.95, 0.62, 0.25));
}

function pk_pkSchlauchSteigleitungLo612V8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkSchlauchSteigleitungLo612V8x14_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(7.5, -57, 90) * millimeter, "topCenter" : vector(7.5, -57, 107.6) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(7.469, -57.005, 106.401) * millimeter, "topCenter" : vector(7.661, -56.973, 110.108) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(7.537, -56.994, 108.916) * millimeter, "topCenter" : vector(8.11, -56.898, 112.582) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(7.864, -56.939, 111.41) * millimeter, "topCenter" : vector(8.812, -56.781, 114.996) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(8.447, -56.842, 113.856) * millimeter, "topCenter" : vector(9.759, -56.624, 117.322) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(9.278, -56.704, 116.227) * millimeter, "topCenter" : vector(10.94, -56.427, 119.535) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s6", { "bottomCenter" : vector(10.349, -56.525, 118.497) * millimeter, "topCenter" : vector(12.344, -56.193, 121.61) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s7", { "bottomCenter" : vector(11.649, -56.309, 120.641) * millimeter, "topCenter" : vector(13.953, -55.924, 123.525) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s8", { "bottomCenter" : vector(13.162, -56.056, 122.635) * millimeter, "topCenter" : vector(15.751, -55.625, 125.26) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s9", { "bottomCenter" : vector(14.873, -55.771, 124.458) * millimeter, "topCenter" : vector(17.718, -55.297, 126.794) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s10", { "bottomCenter" : vector(16.762, -55.456, 126.09) * millimeter, "topCenter" : vector(19.833, -54.944, 128.111) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s11", { "bottomCenter" : vector(18.809, -55.115, 127.512) * millimeter, "topCenter" : vector(22.072, -54.571, 129.197) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s12", { "bottomCenter" : vector(20.992, -54.751, 128.71) * millimeter, "topCenter" : vector(24.41, -54.182, 130.04) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s13", { "bottomCenter" : vector(23.286, -54.369, 129.67) * millimeter, "topCenter" : vector(26.823, -53.779, 130.631) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s14", { "bottomCenter" : vector(25.667, -53.972, 130.382) * millimeter, "topCenter" : vector(29.283, -53.369, 130.962) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s15", { "bottomCenter" : vector(28.108, -53.565, 130.837) * millimeter, "topCenter" : vector(31.764, -52.956, 131.031) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s16", { "bottomCenter" : vector(30.582, -53.153, 131) * millimeter, "topCenter" : vector(33.133, -52.728, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s17", { "bottomCenter" : vector(31.945, -52.901, 131) * millimeter, "topCenter" : vector(35.102, -52.508, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s18", { "bottomCenter" : vector(33.907, -52.607, 131) * millimeter, "topCenter" : vector(37.086, -52.475, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s19", { "bottomCenter" : vector(35.886, -52.5, 131) * millimeter, "topCenter" : vector(45, -52.5, 131) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkSchlauchSteigleitungLo612V8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch Steigleitung lo 6/12 (6/12, R 24, 69 mm)", color(0.45, 0.68, 0.92));
}

function pk_pkBlendeAblassHiV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkBlendeAblassHiV6x12_a0";
    pgOp(context, A0 + "s0", vector(-85, 82.5, 100) * millimeter, vector(-1, 0, 0), vector(0, 0, 1), [[25, 21], [24.923, 21.78], [24.696, 22.531], [24.326, 23.222], [23.828, 23.828], [23.222, 24.326], [22.531, 24.696], [21.78, 24.923], [21, 25], [-21, 25], [-21.78, 24.923], [-22.531, 24.696], [-23.222, 24.326], [-23.828, 23.828], [-24.326, 23.222], [-24.696, 22.531], [-24.923, 21.78], [-25, 21], [-25, -21], [-24.923, -21.78], [-24.696, -22.531], [-24.326, -23.222], [-23.828, -23.828], [-23.222, -24.326], [-22.531, -24.696], [-21.78, -24.923], [-21, -25], [21, -25], [21.78, -24.923], [22.531, -24.696], [23.222, -24.326], [23.828, -23.828], [24.326, -23.222], [24.696, -22.531], [24.923, -21.78], [25, -21]], 4);
    pgOp(context, A0 + "s1", vector(-85, 80.3, 100) * millimeter, vector(-1, 0, 0), vector(0, 0, 1), [[14.7, 12], [14.648, 12.527], [14.494, 13.033], [14.245, 13.5], [13.909, 13.909], [13.5, 14.245], [13.033, 14.494], [12.527, 14.648], [12, 14.7], [-12, 14.7], [-12.527, 14.648], [-13.033, 14.494], [-13.5, 14.245], [-13.909, 13.909], [-14.245, 13.5], [-14.494, 13.033], [-14.648, 12.527], [-14.7, 12], [-14.7, -12], [-14.648, -12.527], [-14.494, -13.033], [-14.245, -13.5], [-13.909, -13.909], [-13.5, -14.245], [-13.033, -14.494], [-12.527, -14.648], [-12, -14.7], [12, -14.7], [12.527, -14.648], [13.033, -14.494], [13.5, -14.245], [13.909, -13.909], [14.245, -13.5], [14.494, -13.033], [14.648, -12.527], [14.7, -12]], 2.21);
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-85, 86, 100) * millimeter, "topCenter" : vector(-85, 99.9, 100) * millimeter, "radius" : 5 * millimeter });
    coneOp(context, A0 + "s3", vector(-85, 99.9, 100) * millimeter, vector(-85, 100.5, 100) * millimeter, 5, 4.4);
    coneOp(context, A0 + "s4", vector(-85, 86.2, 100) * millimeter, vector(-85, 88.5, 100) * millimeter, 7.3, 5);
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(-85, 80.8, 100) * millimeter, "topCenter" : vector(-85, 68.8, 100) * millimeter, "radius" : 4 * millimeter });
    coneOp(context, A0 + "s6", vector(-85, 68.8, 100) * millimeter, vector(-85, 68.3, 100) * millimeter, 4, 3.5);
    coneOp(context, A0 + "s7", vector(-85, 80.6, 100) * millimeter, vector(-85, 78.3, 100) * millimeter, 6.3, 4);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkBlendeAblassHiV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkBlendeAblassHiV6x12_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-85, 87, 100) * millimeter, "topCenter" : vector(-85, 67.3, 100) * millimeter, "radius" : 3 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(-85, 101.5, 100) * millimeter, "topCenter" : vector(-85, 86.5, 100) * millimeter, "radius" : 3.75 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(-65, 87.5, 80) * millimeter, "topCenter" : vector(-65, 81.5, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(-65, 87.5, 120) * millimeter, "topCenter" : vector(-65, 81.5, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(-105, 87.5, 80) * millimeter, "topCenter" : vector(-105, 81.5, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o5", { "bottomCenter" : vector(-105, 87.5, 120) * millimeter, "topCenter" : vector(-105, 81.5, 120) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkBlendeAblassHiV6x12_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Blende Ablass hi (innen 6x12)", color(0.35, 0.62, 0.45));
}

function pk_pkBlendeEingangHiV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkBlendeEingangHiV6x12_a0";
    pgOp(context, A0 + "s0", vector(-30, 82.5, 60) * millimeter, vector(-1, 0, 0), vector(0, 0, 1), [[25, 21], [24.923, 21.78], [24.696, 22.531], [24.326, 23.222], [23.828, 23.828], [23.222, 24.326], [22.531, 24.696], [21.78, 24.923], [21, 25], [-21, 25], [-21.78, 24.923], [-22.531, 24.696], [-23.222, 24.326], [-23.828, 23.828], [-24.326, 23.222], [-24.696, 22.531], [-24.923, 21.78], [-25, 21], [-25, -21], [-24.923, -21.78], [-24.696, -22.531], [-24.326, -23.222], [-23.828, -23.828], [-23.222, -24.326], [-22.531, -24.696], [-21.78, -24.923], [-21, -25], [21, -25], [21.78, -24.923], [22.531, -24.696], [23.222, -24.326], [23.828, -23.828], [24.326, -23.222], [24.696, -22.531], [24.923, -21.78], [25, -21]], 4);
    pgOp(context, A0 + "s1", vector(-30, 80.3, 60) * millimeter, vector(-1, 0, 0), vector(0, 0, 1), [[14.7, 12], [14.648, 12.527], [14.494, 13.033], [14.245, 13.5], [13.909, 13.909], [13.5, 14.245], [13.033, 14.494], [12.527, 14.648], [12, 14.7], [-12, 14.7], [-12.527, 14.648], [-13.033, 14.494], [-13.5, 14.245], [-13.909, 13.909], [-14.245, 13.5], [-14.494, 13.033], [-14.648, 12.527], [-14.7, 12], [-14.7, -12], [-14.648, -12.527], [-14.494, -13.033], [-14.245, -13.5], [-13.909, -13.909], [-13.5, -14.245], [-13.033, -14.494], [-12.527, -14.648], [-12, -14.7], [12, -14.7], [12.527, -14.648], [13.033, -14.494], [13.5, -14.245], [13.909, -13.909], [14.245, -13.5], [14.494, -13.033], [14.648, -12.527], [14.7, -12]], 2.21);
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-30, 86, 60) * millimeter, "topCenter" : vector(-30, 98.5, 60) * millimeter, "radius" : 3.5 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(-30, 88.5, 60) * millimeter, "topCenter" : vector(-30, 89, 60) * millimeter, "radius" : 3.75 * millimeter });
    coneOp(context, A0 + "s4", vector(-30, 89, 60) * millimeter, vector(-30, 91, 60) * millimeter, 3.75, 3.5);
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(-30, 91, 60) * millimeter, "topCenter" : vector(-30, 91.5, 60) * millimeter, "radius" : 3.75 * millimeter });
    coneOp(context, A0 + "s6", vector(-30, 91.5, 60) * millimeter, vector(-30, 93.5, 60) * millimeter, 3.75, 3.5);
    fCylinder(context, A0 + "s7", { "bottomCenter" : vector(-30, 93.5, 60) * millimeter, "topCenter" : vector(-30, 94, 60) * millimeter, "radius" : 3.75 * millimeter });
    coneOp(context, A0 + "s8", vector(-30, 94, 60) * millimeter, vector(-30, 96, 60) * millimeter, 3.75, 3.5);
    fCylinder(context, A0 + "s9", { "bottomCenter" : vector(-30, 96, 60) * millimeter, "topCenter" : vector(-30, 96.5, 60) * millimeter, "radius" : 3.75 * millimeter });
    coneOp(context, A0 + "s10", vector(-30, 96.5, 60) * millimeter, vector(-30, 98.5, 60) * millimeter, 3.75, 3.5);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkBlendeEingangHiV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkBlendeEingangHiV6x12_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-30, 99.5, 60) * millimeter, "topCenter" : vector(-30, 85.5, 60) * millimeter, "radius" : 2.6 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(-10, 87.5, 40) * millimeter, "topCenter" : vector(-10, 81.5, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(-10, 87.5, 80) * millimeter, "topCenter" : vector(-10, 81.5, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(-50, 87.5, 40) * millimeter, "topCenter" : vector(-50, 81.5, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(-50, 87.5, 80) * millimeter, "topCenter" : vector(-50, 81.5, 80) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkBlendeEingangHiV6x12_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "pkBlendeEingangHiV6x12_a2";
    fCuboid(context, A2 + "s0", { "corner1" : vector(-38, 64, 54) * millimeter, "corner2" : vector(-24, 80.31, 66) * millimeter });
    fCylinder(context, A2 + "s1", { "bottomCenter" : vector(-38, 70, 60) * millimeter, "topCenter" : vector(-50, 70, 60) * millimeter, "radius" : 4 * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "pkBlendeEingangHiV6x12_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), "Blende Eingang hi (O2) (6x12, Winkeltülle)", color(0.35, 0.62, 0.45));
}

function pk_pkBlendeEingangLoV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkBlendeEingangLoV6x12_a0";
    pgOp(context, A0 + "s0", vector(30, 82.5, 60) * millimeter, vector(-1, 0, 0), vector(0, 0, 1), [[25, 21], [24.923, 21.78], [24.696, 22.531], [24.326, 23.222], [23.828, 23.828], [23.222, 24.326], [22.531, 24.696], [21.78, 24.923], [21, 25], [-21, 25], [-21.78, 24.923], [-22.531, 24.696], [-23.222, 24.326], [-23.828, 23.828], [-24.326, 23.222], [-24.696, 22.531], [-24.923, 21.78], [-25, 21], [-25, -21], [-24.923, -21.78], [-24.696, -22.531], [-24.326, -23.222], [-23.828, -23.828], [-23.222, -24.326], [-22.531, -24.696], [-21.78, -24.923], [-21, -25], [21, -25], [21.78, -24.923], [22.531, -24.696], [23.222, -24.326], [23.828, -23.828], [24.326, -23.222], [24.696, -22.531], [24.923, -21.78], [25, -21]], 4);
    pgOp(context, A0 + "s1", vector(30, 80.3, 60) * millimeter, vector(-1, 0, 0), vector(0, 0, 1), [[14.7, 12], [14.648, 12.527], [14.494, 13.033], [14.245, 13.5], [13.909, 13.909], [13.5, 14.245], [13.033, 14.494], [12.527, 14.648], [12, 14.7], [-12, 14.7], [-12.527, 14.648], [-13.033, 14.494], [-13.5, 14.245], [-13.909, 13.909], [-14.245, 13.5], [-14.494, 13.033], [-14.648, 12.527], [-14.7, 12], [-14.7, -12], [-14.648, -12.527], [-14.494, -13.033], [-14.245, -13.5], [-13.909, -13.909], [-13.5, -14.245], [-13.033, -14.494], [-12.527, -14.648], [-12, -14.7], [12, -14.7], [12.527, -14.648], [13.033, -14.494], [13.5, -14.245], [13.909, -13.909], [14.245, -13.5], [14.494, -13.033], [14.648, -12.527], [14.7, -12]], 2.21);
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(30, 86, 60) * millimeter, "topCenter" : vector(30, 102.7, 60) * millimeter, "radius" : 11.25 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(30, 89.5, 60) * millimeter, "topCenter" : vector(30, 90.3, 60) * millimeter, "radius" : 12 * millimeter });
    coneOp(context, A0 + "s4", vector(30, 90.3, 60) * millimeter, vector(30, 92.8, 60) * millimeter, 12, 11.25);
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(30, 92.8, 60) * millimeter, "topCenter" : vector(30, 93.6, 60) * millimeter, "radius" : 12 * millimeter });
    coneOp(context, A0 + "s6", vector(30, 93.6, 60) * millimeter, vector(30, 96.1, 60) * millimeter, 12, 11.25);
    fCylinder(context, A0 + "s7", { "bottomCenter" : vector(30, 96.1, 60) * millimeter, "topCenter" : vector(30, 96.9, 60) * millimeter, "radius" : 12 * millimeter });
    coneOp(context, A0 + "s8", vector(30, 96.9, 60) * millimeter, vector(30, 99.4, 60) * millimeter, 12, 11.25);
    fCylinder(context, A0 + "s9", { "bottomCenter" : vector(30, 99.4, 60) * millimeter, "topCenter" : vector(30, 100.2, 60) * millimeter, "radius" : 12 * millimeter });
    coneOp(context, A0 + "s10", vector(30, 100.2, 60) * millimeter, vector(30, 102.7, 60) * millimeter, 12, 11.25);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkBlendeEingangLoV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkBlendeEingangLoV6x12_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(30, 103.7, 60) * millimeter, "topCenter" : vector(30, 85.5, 60) * millimeter, "radius" : 10.2 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(50, 87.5, 40) * millimeter, "topCenter" : vector(50, 81.5, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(50, 87.5, 80) * millimeter, "topCenter" : vector(50, 81.5, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(10, 87.5, 40) * millimeter, "topCenter" : vector(10, 81.5, 40) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(10, 87.5, 80) * millimeter, "topCenter" : vector(10, 81.5, 80) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkBlendeEingangLoV6x12_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "pkBlendeEingangLoV6x12_a2";
    fCuboid(context, A2 + "s0", { "corner1" : vector(24, 64, 54) * millimeter, "corner2" : vector(38, 80.31, 66) * millimeter });
    fCylinder(context, A2 + "s1", { "bottomCenter" : vector(38, 70, 60) * millimeter, "topCenter" : vector(50, 70, 60) * millimeter, "radius" : 4 * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "pkBlendeEingangLoV6x12_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), "Blende Eingang lo (CPAP) (6x12, Winkeltülle)", color(0.35, 0.62, 0.45));
}

function pk_pkBlendeAblassLoV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkBlendeAblassLoV6x12_a0";
    pgOp(context, A0 + "s0", vector(85, 82.5, 100) * millimeter, vector(-1, 0, 0), vector(0, 0, 1), [[25, 21], [24.923, 21.78], [24.696, 22.531], [24.326, 23.222], [23.828, 23.828], [23.222, 24.326], [22.531, 24.696], [21.78, 24.923], [21, 25], [-21, 25], [-21.78, 24.923], [-22.531, 24.696], [-23.222, 24.326], [-23.828, 23.828], [-24.326, 23.222], [-24.696, 22.531], [-24.923, 21.78], [-25, 21], [-25, -21], [-24.923, -21.78], [-24.696, -22.531], [-24.326, -23.222], [-23.828, -23.828], [-23.222, -24.326], [-22.531, -24.696], [-21.78, -24.923], [-21, -25], [21, -25], [21.78, -24.923], [22.531, -24.696], [23.222, -24.326], [23.828, -23.828], [24.326, -23.222], [24.696, -22.531], [24.923, -21.78], [25, -21]], 4);
    pgOp(context, A0 + "s1", vector(85, 80.3, 100) * millimeter, vector(-1, 0, 0), vector(0, 0, 1), [[14.7, 12], [14.648, 12.527], [14.494, 13.033], [14.245, 13.5], [13.909, 13.909], [13.5, 14.245], [13.033, 14.494], [12.527, 14.648], [12, 14.7], [-12, 14.7], [-12.527, 14.648], [-13.033, 14.494], [-13.5, 14.245], [-13.909, 13.909], [-14.245, 13.5], [-14.494, 13.033], [-14.648, 12.527], [-14.7, 12], [-14.7, -12], [-14.648, -12.527], [-14.494, -13.033], [-14.245, -13.5], [-13.909, -13.909], [-13.5, -14.245], [-13.033, -14.494], [-12.527, -14.648], [-12, -14.7], [12, -14.7], [12.527, -14.648], [13.033, -14.494], [13.5, -14.245], [13.909, -13.909], [14.245, -13.5], [14.494, -13.033], [14.648, -12.527], [14.7, -12]], 2.21);
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(85, 86, 100) * millimeter, "topCenter" : vector(85, 99.9, 100) * millimeter, "radius" : 5 * millimeter });
    coneOp(context, A0 + "s3", vector(85, 99.9, 100) * millimeter, vector(85, 100.5, 100) * millimeter, 5, 4.4);
    coneOp(context, A0 + "s4", vector(85, 86.2, 100) * millimeter, vector(85, 88.5, 100) * millimeter, 7.3, 5);
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(85, 80.8, 100) * millimeter, "topCenter" : vector(85, 68.8, 100) * millimeter, "radius" : 4 * millimeter });
    coneOp(context, A0 + "s6", vector(85, 68.8, 100) * millimeter, vector(85, 68.3, 100) * millimeter, 4, 3.5);
    coneOp(context, A0 + "s7", vector(85, 80.6, 100) * millimeter, vector(85, 78.3, 100) * millimeter, 6.3, 4);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkBlendeAblassLoV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "pkBlendeAblassLoV6x12_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(85, 87, 100) * millimeter, "topCenter" : vector(85, 67.3, 100) * millimeter, "radius" : 3 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(85, 101.5, 100) * millimeter, "topCenter" : vector(85, 86.5, 100) * millimeter, "radius" : 3.75 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(105, 87.5, 80) * millimeter, "topCenter" : vector(105, 81.5, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(105, 87.5, 120) * millimeter, "topCenter" : vector(105, 81.5, 120) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(65, 87.5, 80) * millimeter, "topCenter" : vector(65, 81.5, 80) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o5", { "bottomCenter" : vector(65, 87.5, 120) * millimeter, "topCenter" : vector(65, 81.5, 120) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "pkBlendeAblassLoV6x12_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Blende Ablass lo (innen 6x12)", color(0.35, 0.62, 0.45));
}

function pk_pkSplitterHiV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkSplitterHiV6x12_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-118.5, -48, 31.5) * millimeter, "corner2" : vector(-98.5, -36, 92.5) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-98.5, -42, 86.5) * millimeter, "topCenter" : vector(-86.5, -42, 86.5) * millimeter, "radius" : 4 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-98.5, -42, 37.5) * millimeter, "topCenter" : vector(-86.5, -42, 37.5) * millimeter, "radius" : 4 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(-112.5, -36, 60) * millimeter, "topCenter" : vector(-112.5, -24, 60) * millimeter, "radius" : 4 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkSplitterHiV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Splitter hi außen (6x12)", color(0.55, 0.55, 0.85));
}

function pk_pkWAblassHiV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkWAblassHiV6x12_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-21.5, -48, 69) * millimeter, "corner2" : vector(-0.5, -36, 92.5) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-21.5, -42, 86.5) * millimeter, "topCenter" : vector(-33.5, -42, 86.5) * millimeter, "radius" : 4 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-7.5, -36, 75) * millimeter, "topCenter" : vector(-7.5, -24, 75) * millimeter, "radius" : 4 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkWAblassHiV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Ablass-Winkel hi innen (6x12)", color(0.55, 0.55, 0.85));
}

function pk_pkWZufuhrHiV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkWZufuhrHiV6x12_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-21.5, -63, 31.5) * millimeter, "corner2" : vector(-0.5, -36, 43.5) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-21.5, -42, 37.5) * millimeter, "topCenter" : vector(-33.5, -42, 37.5) * millimeter, "radius" : 4 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-7.5, -57, 43.5) * millimeter, "topCenter" : vector(-7.5, -57, 55.5) * millimeter, "radius" : 4 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkWZufuhrHiV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Zufuhr-Winkel hi innen (6x12)", color(0.55, 0.55, 0.85));
}

function pk_pkSplitterLoV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkSplitterLoV6x12_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(98.5, -48, 31.5) * millimeter, "corner2" : vector(118.5, -36, 92.5) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(98.5, -42, 86.5) * millimeter, "topCenter" : vector(86.5, -42, 86.5) * millimeter, "radius" : 4 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(98.5, -42, 37.5) * millimeter, "topCenter" : vector(86.5, -42, 37.5) * millimeter, "radius" : 4 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(112.5, -36, 60) * millimeter, "topCenter" : vector(112.5, -24, 60) * millimeter, "radius" : 4 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkSplitterLoV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Splitter lo außen (6x12)", color(0.55, 0.55, 0.85));
}

function pk_pkWAblassLoV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkWAblassLoV6x12_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(0.5, -48, 69) * millimeter, "corner2" : vector(21.5, -36, 92.5) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(21.5, -42, 86.5) * millimeter, "topCenter" : vector(33.5, -42, 86.5) * millimeter, "radius" : 4 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(7.5, -36, 75) * millimeter, "topCenter" : vector(7.5, -24, 75) * millimeter, "radius" : 4 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkWAblassLoV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Ablass-Winkel lo innen (6x12)", color(0.55, 0.55, 0.85));
}

function pk_pkWZufuhrLoV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkWZufuhrLoV6x12_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(0.5, -63, 31.5) * millimeter, "corner2" : vector(21.5, -36, 43.5) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(21.5, -42, 37.5) * millimeter, "topCenter" : vector(33.5, -42, 37.5) * millimeter, "radius" : 4 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(7.5, -57, 43.5) * millimeter, "topCenter" : vector(7.5, -57, 55.5) * millimeter, "radius" : 4 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkWZufuhrLoV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Zufuhr-Winkel lo innen (6x12)", color(0.55, 0.55, 0.85));
}

function pk_pkSchlauchEingangHiV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkSchlauchEingangHiV6x12_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-38, 70, 60) * millimeter, "topCenter" : vector(-89.1, 70, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-87.901, 70.031, 60) * millimeter, "topCenter" : vector(-91.608, 69.837, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-90.416, 69.962, 60) * millimeter, "topCenter" : vector(-94.082, 69.382, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(-92.91, 69.631, 60) * millimeter, "topCenter" : vector(-96.496, 68.67, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(-95.356, 69.04, 60) * millimeter, "topCenter" : vector(-98.822, 67.71, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(-97.727, 68.197, 60) * millimeter, "topCenter" : vector(-101.035, 66.512, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s6", { "bottomCenter" : vector(-99.997, 67.111, 60) * millimeter, "topCenter" : vector(-103.11, 65.09, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s7", { "bottomCenter" : vector(-102.141, 65.794, 60) * millimeter, "topCenter" : vector(-105.025, 63.458, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s8", { "bottomCenter" : vector(-104.135, 64.26, 60) * millimeter, "topCenter" : vector(-106.76, 61.635, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s9", { "bottomCenter" : vector(-105.958, 62.525, 60) * millimeter, "topCenter" : vector(-108.294, 59.641, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s10", { "bottomCenter" : vector(-107.59, 60.61, 60) * millimeter, "topCenter" : vector(-109.611, 57.497, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s11", { "bottomCenter" : vector(-109.012, 58.535, 60) * millimeter, "topCenter" : vector(-110.697, 55.227, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s12", { "bottomCenter" : vector(-110.21, 56.322, 60) * millimeter, "topCenter" : vector(-111.54, 52.856, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s13", { "bottomCenter" : vector(-111.17, 53.996, 60) * millimeter, "topCenter" : vector(-112.131, 50.41, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s14", { "bottomCenter" : vector(-111.882, 51.582, 60) * millimeter, "topCenter" : vector(-112.462, 47.916, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s15", { "bottomCenter" : vector(-112.337, 49.108, 60) * millimeter, "topCenter" : vector(-112.531, 45.401, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s16", { "bottomCenter" : vector(-112.5, 46.6, 60) * millimeter, "topCenter" : vector(-112.5, -36, 60) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkSchlauchEingangHiV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch Eingang hi (6/12, R 24, 170 mm)", color(0.45, 0.68, 0.92));
}

function pk_pkSchlauchQvHiObenV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkSchlauchQvHiObenV6x12_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-21.5, -42, 86.5) * millimeter, "topCenter" : vector(-98.5, -42, 86.5) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkSchlauchQvHiObenV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch QV hi oben (6/12, R 24, 77 mm)", color(0.45, 0.68, 0.92));
}

function pk_pkSchlauchQvHiUntenV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkSchlauchQvHiUntenV6x12_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-21.5, -42, 37.5) * millimeter, "topCenter" : vector(-98.5, -42, 37.5) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkSchlauchQvHiUntenV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch QV hi unten (6/12, R 24, 77 mm)", color(0.45, 0.68, 0.92));
}

function pk_pkSchlauchAblassHiV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkSchlauchAblassHiV6x12_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-7.5, -36, 75) * millimeter, "topCenter" : vector(-7.5, -15.677, 75) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-7.5, -16.877, 74.972) * millimeter, "topCenter" : vector(-7.5, -13.411, 75.136) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-7.5, -14.604, 75.022) * millimeter, "topCenter" : vector(-7.5, -11.169, 75.513) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(-7.5, -12.353, 75.315) * millimeter, "topCenter" : vector(-7.5, 10.897, 79.768) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(-7.47, 9.721, 79.536) * millimeter, "topCenter" : vector(-7.653, 13.295, 80.258) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(-7.533, 12.129, 80.01) * millimeter, "topCenter" : vector(-8.079, 15.652, 80.798) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s6", { "bottomCenter" : vector(-7.841, 14.509, 80.53) * millimeter, "topCenter" : vector(-8.745, 17.944, 81.374) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s7", { "bottomCenter" : vector(-8.391, 16.836, 81.089) * millimeter, "topCenter" : vector(-9.643, 20.147, 81.981) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s8", { "bottomCenter" : vector(-9.177, 19.085, 81.682) * millimeter, "topCenter" : vector(-10.765, 22.238, 82.613) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s9", { "bottomCenter" : vector(-10.19, 21.233, 82.302) * millimeter, "topCenter" : vector(-12.097, 24.195, 83.263) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s10", { "bottomCenter" : vector(-11.422, 23.258, 82.944) * millimeter, "topCenter" : vector(-13.627, 25.998, 83.924) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s11", { "bottomCenter" : vector(-12.857, 25.139, 83.601) * millimeter, "topCenter" : vector(-15.339, 27.627, 84.59) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s12", { "bottomCenter" : vector(-14.482, 26.855, 84.265) * millimeter, "topCenter" : vector(-17.214, 29.067, 85.252) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s13", { "bottomCenter" : vector(-16.28, 28.389, 84.93) * millimeter, "topCenter" : vector(-19.233, 30.302, 85.906) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s14", { "bottomCenter" : vector(-18.231, 29.726, 85.589) * millimeter, "topCenter" : vector(-21.375, 31.319, 86.543) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s15", { "bottomCenter" : vector(-20.316, 30.85, 86.234) * millimeter, "topCenter" : vector(-23.618, 32.107, 87.157) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s16", { "bottomCenter" : vector(-22.513, 31.751, 86.86) * millimeter, "topCenter" : vector(-25.938, 32.658, 87.741) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s17", { "bottomCenter" : vector(-24.798, 32.419, 87.46) * millimeter, "topCenter" : vector(-28.311, 32.967, 88.29) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s18", { "bottomCenter" : vector(-27.148, 32.847, 88.027) * millimeter, "topCenter" : vector(-30.713, 33.03, 88.798) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s19", { "bottomCenter" : vector(-29.539, 33, 88.55) * millimeter, "topCenter" : vector(-62.083, 33, 95.269) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s20", { "bottomCenter" : vector(-60.909, 32.969, 95.026) * millimeter, "topCenter" : vector(-64.539, 33.163, 95.776) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s21", { "bottomCenter" : vector(-63.372, 33.038, 95.535) * millimeter, "topCenter" : vector(-66.963, 33.618, 96.276) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s22", { "bottomCenter" : vector(-65.815, 33.369, 96.039) * millimeter, "topCenter" : vector(-69.326, 34.33, 96.764) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s23", { "bottomCenter" : vector(-68.21, 33.96, 96.534) * millimeter, "topCenter" : vector(-71.604, 35.29, 97.234) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s24", { "bottomCenter" : vector(-70.532, 34.803, 97.013) * millimeter, "topCenter" : vector(-73.771, 36.488, 97.682) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s25", { "bottomCenter" : vector(-72.755, 35.889, 97.472) * millimeter, "topCenter" : vector(-75.804, 37.91, 98.101) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s26", { "bottomCenter" : vector(-74.855, 37.206, 97.905) * millimeter, "topCenter" : vector(-77.68, 39.542, 98.489) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s27", { "bottomCenter" : vector(-76.808, 38.74, 98.309) * millimeter, "topCenter" : vector(-79.378, 41.365, 98.839) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s28", { "bottomCenter" : vector(-78.593, 40.475, 98.677) * millimeter, "topCenter" : vector(-80.881, 43.359, 99.15) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s29", { "bottomCenter" : vector(-80.191, 42.39, 99.007) * millimeter, "topCenter" : vector(-82.171, 45.503, 99.416) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s30", { "bottomCenter" : vector(-81.584, 44.465, 99.295) * millimeter, "topCenter" : vector(-83.235, 47.773, 99.636) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s31", { "bottomCenter" : vector(-82.757, 46.678, 99.537) * millimeter, "topCenter" : vector(-84.06, 50.144, 99.806) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s32", { "bottomCenter" : vector(-83.698, 49.004, 99.731) * millimeter, "topCenter" : vector(-84.638, 52.59, 99.925) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s33", { "bottomCenter" : vector(-84.394, 51.418, 99.875) * millimeter, "topCenter" : vector(-84.963, 55.084, 99.992) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s34", { "bottomCenter" : vector(-84.84, 53.892, 99.967) * millimeter, "topCenter" : vector(-85.031, 57.599, 100.006) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s35", { "bottomCenter" : vector(-85, 56.4, 100) * millimeter, "topCenter" : vector(-85, 80.3, 100) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkSchlauchAblassHiV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch Ablass hi (6/12, R 24, 177 mm)", color(0.45, 0.68, 0.92));
}

function pk_pkSchlauchSteigleitungHiV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkSchlauchSteigleitungHiV6x12_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-7.5, -57, 43.5) * millimeter, "topCenter" : vector(-7.5, -57, 107.6) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-7.469, -57.005, 106.401) * millimeter, "topCenter" : vector(-7.661, -56.973, 110.108) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-7.537, -56.994, 108.916) * millimeter, "topCenter" : vector(-8.11, -56.898, 112.582) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(-7.864, -56.939, 111.41) * millimeter, "topCenter" : vector(-8.812, -56.781, 114.996) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(-8.447, -56.842, 113.856) * millimeter, "topCenter" : vector(-9.759, -56.624, 117.322) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(-9.278, -56.704, 116.227) * millimeter, "topCenter" : vector(-10.94, -56.427, 119.535) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s6", { "bottomCenter" : vector(-10.349, -56.525, 118.497) * millimeter, "topCenter" : vector(-12.344, -56.193, 121.61) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s7", { "bottomCenter" : vector(-11.649, -56.309, 120.641) * millimeter, "topCenter" : vector(-13.953, -55.924, 123.525) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s8", { "bottomCenter" : vector(-13.162, -56.056, 122.635) * millimeter, "topCenter" : vector(-15.751, -55.625, 125.26) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s9", { "bottomCenter" : vector(-14.873, -55.771, 124.458) * millimeter, "topCenter" : vector(-17.718, -55.297, 126.794) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s10", { "bottomCenter" : vector(-16.762, -55.456, 126.09) * millimeter, "topCenter" : vector(-19.833, -54.944, 128.111) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s11", { "bottomCenter" : vector(-18.809, -55.115, 127.512) * millimeter, "topCenter" : vector(-22.072, -54.571, 129.197) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s12", { "bottomCenter" : vector(-20.992, -54.751, 128.71) * millimeter, "topCenter" : vector(-24.41, -54.182, 130.04) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s13", { "bottomCenter" : vector(-23.286, -54.369, 129.67) * millimeter, "topCenter" : vector(-26.823, -53.779, 130.631) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s14", { "bottomCenter" : vector(-25.667, -53.972, 130.382) * millimeter, "topCenter" : vector(-29.283, -53.369, 130.962) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s15", { "bottomCenter" : vector(-28.108, -53.565, 130.837) * millimeter, "topCenter" : vector(-31.764, -52.956, 131.031) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s16", { "bottomCenter" : vector(-30.582, -53.153, 131) * millimeter, "topCenter" : vector(-33.133, -52.728, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s17", { "bottomCenter" : vector(-31.945, -52.901, 131) * millimeter, "topCenter" : vector(-35.102, -52.508, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s18", { "bottomCenter" : vector(-33.907, -52.607, 131) * millimeter, "topCenter" : vector(-37.086, -52.475, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s19", { "bottomCenter" : vector(-35.886, -52.5, 131) * millimeter, "topCenter" : vector(-46, -52.5, 131) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkSchlauchSteigleitungHiV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch Steigleitung hi (6/12, R 24, 116 mm)", color(0.45, 0.68, 0.92));
}

function pk_pkSchlauchEingangLoV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkSchlauchEingangLoV6x12_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(38, 70, 60) * millimeter, "topCenter" : vector(89.1, 70, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(87.901, 70.031, 60) * millimeter, "topCenter" : vector(91.608, 69.837, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(90.416, 69.962, 60) * millimeter, "topCenter" : vector(94.082, 69.382, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(92.91, 69.631, 60) * millimeter, "topCenter" : vector(96.496, 68.67, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(95.356, 69.04, 60) * millimeter, "topCenter" : vector(98.822, 67.71, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(97.727, 68.197, 60) * millimeter, "topCenter" : vector(101.035, 66.512, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s6", { "bottomCenter" : vector(99.997, 67.111, 60) * millimeter, "topCenter" : vector(103.11, 65.09, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s7", { "bottomCenter" : vector(102.141, 65.794, 60) * millimeter, "topCenter" : vector(105.025, 63.458, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s8", { "bottomCenter" : vector(104.135, 64.26, 60) * millimeter, "topCenter" : vector(106.76, 61.635, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s9", { "bottomCenter" : vector(105.958, 62.525, 60) * millimeter, "topCenter" : vector(108.294, 59.641, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s10", { "bottomCenter" : vector(107.59, 60.61, 60) * millimeter, "topCenter" : vector(109.611, 57.497, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s11", { "bottomCenter" : vector(109.012, 58.535, 60) * millimeter, "topCenter" : vector(110.697, 55.227, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s12", { "bottomCenter" : vector(110.21, 56.322, 60) * millimeter, "topCenter" : vector(111.54, 52.856, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s13", { "bottomCenter" : vector(111.17, 53.996, 60) * millimeter, "topCenter" : vector(112.131, 50.41, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s14", { "bottomCenter" : vector(111.882, 51.582, 60) * millimeter, "topCenter" : vector(112.462, 47.916, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s15", { "bottomCenter" : vector(112.337, 49.108, 60) * millimeter, "topCenter" : vector(112.531, 45.401, 60) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s16", { "bottomCenter" : vector(112.5, 46.6, 60) * millimeter, "topCenter" : vector(112.5, -36, 60) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkSchlauchEingangLoV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch Eingang lo (6/12, R 24, 170 mm)", color(0.45, 0.68, 0.92));
}

function pk_pkSchlauchQvLoObenV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkSchlauchQvLoObenV6x12_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(21.5, -42, 86.5) * millimeter, "topCenter" : vector(98.5, -42, 86.5) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkSchlauchQvLoObenV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch QV lo oben (6/12, R 24, 77 mm)", color(0.45, 0.68, 0.92));
}

function pk_pkSchlauchQvLoUntenV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkSchlauchQvLoUntenV6x12_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(21.5, -42, 37.5) * millimeter, "topCenter" : vector(98.5, -42, 37.5) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkSchlauchQvLoUntenV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch QV lo unten (6/12, R 24, 77 mm)", color(0.45, 0.68, 0.92));
}

function pk_pkSchlauchAblassLoV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkSchlauchAblassLoV6x12_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(7.5, -36, 75) * millimeter, "topCenter" : vector(7.5, -15.677, 75) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(7.5, -16.877, 74.972) * millimeter, "topCenter" : vector(7.5, -13.411, 75.136) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(7.5, -14.604, 75.022) * millimeter, "topCenter" : vector(7.5, -11.169, 75.513) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(7.5, -12.353, 75.315) * millimeter, "topCenter" : vector(7.5, 10.897, 79.768) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(7.47, 9.721, 79.536) * millimeter, "topCenter" : vector(7.653, 13.295, 80.258) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(7.533, 12.129, 80.01) * millimeter, "topCenter" : vector(8.079, 15.652, 80.798) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s6", { "bottomCenter" : vector(7.841, 14.509, 80.53) * millimeter, "topCenter" : vector(8.745, 17.944, 81.374) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s7", { "bottomCenter" : vector(8.391, 16.836, 81.089) * millimeter, "topCenter" : vector(9.643, 20.147, 81.981) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s8", { "bottomCenter" : vector(9.177, 19.085, 81.682) * millimeter, "topCenter" : vector(10.765, 22.238, 82.613) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s9", { "bottomCenter" : vector(10.19, 21.233, 82.302) * millimeter, "topCenter" : vector(12.097, 24.195, 83.263) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s10", { "bottomCenter" : vector(11.422, 23.258, 82.944) * millimeter, "topCenter" : vector(13.627, 25.998, 83.924) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s11", { "bottomCenter" : vector(12.857, 25.139, 83.601) * millimeter, "topCenter" : vector(15.339, 27.627, 84.59) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s12", { "bottomCenter" : vector(14.482, 26.855, 84.265) * millimeter, "topCenter" : vector(17.214, 29.067, 85.252) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s13", { "bottomCenter" : vector(16.28, 28.389, 84.93) * millimeter, "topCenter" : vector(19.233, 30.302, 85.906) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s14", { "bottomCenter" : vector(18.231, 29.726, 85.589) * millimeter, "topCenter" : vector(21.375, 31.319, 86.543) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s15", { "bottomCenter" : vector(20.316, 30.85, 86.234) * millimeter, "topCenter" : vector(23.618, 32.107, 87.157) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s16", { "bottomCenter" : vector(22.513, 31.751, 86.86) * millimeter, "topCenter" : vector(25.938, 32.658, 87.741) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s17", { "bottomCenter" : vector(24.798, 32.419, 87.46) * millimeter, "topCenter" : vector(28.311, 32.967, 88.29) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s18", { "bottomCenter" : vector(27.148, 32.847, 88.027) * millimeter, "topCenter" : vector(30.713, 33.03, 88.798) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s19", { "bottomCenter" : vector(29.539, 33, 88.55) * millimeter, "topCenter" : vector(62.083, 33, 95.269) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s20", { "bottomCenter" : vector(60.909, 32.969, 95.026) * millimeter, "topCenter" : vector(64.539, 33.163, 95.776) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s21", { "bottomCenter" : vector(63.372, 33.038, 95.535) * millimeter, "topCenter" : vector(66.963, 33.618, 96.276) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s22", { "bottomCenter" : vector(65.815, 33.369, 96.039) * millimeter, "topCenter" : vector(69.326, 34.33, 96.764) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s23", { "bottomCenter" : vector(68.21, 33.96, 96.534) * millimeter, "topCenter" : vector(71.604, 35.29, 97.234) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s24", { "bottomCenter" : vector(70.532, 34.803, 97.013) * millimeter, "topCenter" : vector(73.771, 36.488, 97.682) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s25", { "bottomCenter" : vector(72.755, 35.889, 97.472) * millimeter, "topCenter" : vector(75.804, 37.91, 98.101) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s26", { "bottomCenter" : vector(74.855, 37.206, 97.905) * millimeter, "topCenter" : vector(77.68, 39.542, 98.489) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s27", { "bottomCenter" : vector(76.808, 38.74, 98.309) * millimeter, "topCenter" : vector(79.378, 41.365, 98.839) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s28", { "bottomCenter" : vector(78.593, 40.475, 98.677) * millimeter, "topCenter" : vector(80.881, 43.359, 99.15) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s29", { "bottomCenter" : vector(80.191, 42.39, 99.007) * millimeter, "topCenter" : vector(82.171, 45.503, 99.416) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s30", { "bottomCenter" : vector(81.584, 44.465, 99.295) * millimeter, "topCenter" : vector(83.235, 47.773, 99.636) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s31", { "bottomCenter" : vector(82.757, 46.678, 99.537) * millimeter, "topCenter" : vector(84.06, 50.144, 99.806) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s32", { "bottomCenter" : vector(83.698, 49.004, 99.731) * millimeter, "topCenter" : vector(84.638, 52.59, 99.925) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s33", { "bottomCenter" : vector(84.394, 51.418, 99.875) * millimeter, "topCenter" : vector(84.963, 55.084, 99.992) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s34", { "bottomCenter" : vector(84.84, 53.892, 99.967) * millimeter, "topCenter" : vector(85.031, 57.599, 100.006) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s35", { "bottomCenter" : vector(85, 56.4, 100) * millimeter, "topCenter" : vector(85, 80.3, 100) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkSchlauchAblassLoV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch Ablass lo (6/12, R 24, 177 mm)", color(0.45, 0.68, 0.92));
}

function pk_pkSchlauchSteigleitungLoV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "pkSchlauchSteigleitungLoV6x12_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(7.5, -57, 43.5) * millimeter, "topCenter" : vector(7.5, -57, 107.6) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(7.469, -57.005, 106.401) * millimeter, "topCenter" : vector(7.661, -56.973, 110.108) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(7.537, -56.994, 108.916) * millimeter, "topCenter" : vector(8.11, -56.898, 112.582) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(7.864, -56.939, 111.41) * millimeter, "topCenter" : vector(8.812, -56.781, 114.996) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(8.447, -56.842, 113.856) * millimeter, "topCenter" : vector(9.759, -56.624, 117.322) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(9.278, -56.704, 116.227) * millimeter, "topCenter" : vector(10.94, -56.427, 119.535) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s6", { "bottomCenter" : vector(10.349, -56.525, 118.497) * millimeter, "topCenter" : vector(12.344, -56.193, 121.61) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s7", { "bottomCenter" : vector(11.649, -56.309, 120.641) * millimeter, "topCenter" : vector(13.953, -55.924, 123.525) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s8", { "bottomCenter" : vector(13.162, -56.056, 122.635) * millimeter, "topCenter" : vector(15.751, -55.625, 125.26) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s9", { "bottomCenter" : vector(14.873, -55.771, 124.458) * millimeter, "topCenter" : vector(17.718, -55.297, 126.794) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s10", { "bottomCenter" : vector(16.762, -55.456, 126.09) * millimeter, "topCenter" : vector(19.833, -54.944, 128.111) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s11", { "bottomCenter" : vector(18.809, -55.115, 127.512) * millimeter, "topCenter" : vector(22.072, -54.571, 129.197) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s12", { "bottomCenter" : vector(20.992, -54.751, 128.71) * millimeter, "topCenter" : vector(24.41, -54.182, 130.04) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s13", { "bottomCenter" : vector(23.286, -54.369, 129.67) * millimeter, "topCenter" : vector(26.823, -53.779, 130.631) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s14", { "bottomCenter" : vector(25.667, -53.972, 130.382) * millimeter, "topCenter" : vector(29.283, -53.369, 130.962) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s15", { "bottomCenter" : vector(28.108, -53.565, 130.837) * millimeter, "topCenter" : vector(31.764, -52.956, 131.031) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s16", { "bottomCenter" : vector(30.582, -53.153, 131) * millimeter, "topCenter" : vector(33.133, -52.728, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s17", { "bottomCenter" : vector(31.945, -52.901, 131) * millimeter, "topCenter" : vector(35.102, -52.508, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s18", { "bottomCenter" : vector(33.907, -52.607, 131) * millimeter, "topCenter" : vector(37.086, -52.475, 131) * millimeter, "radius" : 6 * millimeter });
    fCylinder(context, A0 + "s19", { "bottomCenter" : vector(35.886, -52.5, 131) * millimeter, "topCenter" : vector(45, -52.5, 131) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "pkSchlauchSteigleitungLoV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch Steigleitung lo (6/12, R 24, 115 mm)", color(0.45, 0.68, 0.92));
}

export enum ProduktkastenVariante
{
    annotation { "Name" : "8 x 14" }
    V8X14,
    annotation { "Name" : "6 x 12" }
    V6X12
}

annotation { "Feature Type Name" : "Produktkasten (Konzept, Schlauch 6x12 / 8x14)" }
export const produktkasten = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Schlauch innen" }
        definition.variante is ProduktkastenVariante;
    }
    {
        const prog = new box("");
        var failed = [];
        var okCount = 0;
        try
        {
            pk_pkWanne(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkWanne @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkAufsatz(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkAufsatz @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkRahmen(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkRahmen @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkKlappeAuf(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkKlappeAuf @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkScharnier1Auf(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkScharnier1Auf @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkScharnier2Auf(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkScharnier2Auf @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkDisplayAuf(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkDisplayAuf @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkDisplaySteckerAuf(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkDisplaySteckerAuf @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkWandler5V(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkWandler5V @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkBuchse12V(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkBuchse12V @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkQVLPlatte(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkQVLPlatte @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkQVLAmbossO(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkQVLAmbossO @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkQVLAmbossU(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkQVLAmbossU @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkQVLSteg(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkQVLSteg @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkQVLWelle(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkQVLWelle @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkQVLRing(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkQVLRing @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkQVLHuelse(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkQVLHuelse @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkQVLHohlrad(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkQVLHohlrad @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkQVLRitzel(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkQVLRitzel @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkQVLGetriebeplatte(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkQVLGetriebeplatte @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkQVLL6203H(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkQVLL6203H @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkQVLL6203V(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkQVLL6203V @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkQVLL6200(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkQVLL6200 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkQVLM8(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkQVLM8 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkQVLNema(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkQVLNema @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkRiegelUL(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkRiegelUL @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkRiegelOL(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkRiegelOL @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkQVRPlatte(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkQVRPlatte @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkQVRAmbossO(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkQVRAmbossO @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkQVRAmbossU(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkQVRAmbossU @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkQVRSteg(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkQVRSteg @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkQVRWelle(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkQVRWelle @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkQVRRing(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkQVRRing @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkQVRHuelse(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkQVRHuelse @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkQVRHohlrad(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkQVRHohlrad @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkQVRRitzel(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkQVRRitzel @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkQVRGetriebeplatte(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkQVRGetriebeplatte @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkQVRL6203H(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkQVRL6203H @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkQVRL6203V(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkQVRL6203V @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkQVRL6200(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkQVRL6200 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkQVRM8(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkQVRM8 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkQVRNema(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkQVRNema @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkRiegelUR(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkRiegelUR @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkRiegelOR(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkRiegelOR @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkKonsole1(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkKonsole1 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkKonsole2(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkKonsole2 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkKonsole3(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkKonsole3 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkKonsole4(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkKonsole4 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkKonsole5(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkKonsole5 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkKonsole6(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkKonsole6 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkZwischenboden(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkZwischenboden @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkOCSHalterHi(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkOCSHalterHi @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkOCSHi(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkOCSHi @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkOCSHalterLo(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkOCSHalterLo @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkOCSLo(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkOCSLo @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkOCSHalterMix(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkOCSHalterMix @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkOCSMix(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkOCSMix @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkTStueck(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkTStueck @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkTraegerPi(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkTraegerPi @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkPi(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkPi @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkTraegerPico(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkTraegerPico @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkPico(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkPico @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkSchlauchHiT(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkSchlauchHiT @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkSchlauchLoT(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkSchlauchLoT @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkSchlauchTMix(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkSchlauchTMix @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkSchlauchMixPatient(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkSchlauchMixPatient @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V8X14)
        try
        {
            pk_pkBlendeAblassHiV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkBlendeAblassHiV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V8X14)
        try
        {
            pk_pkBlendeEingangHiV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkBlendeEingangHiV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V8X14)
        try
        {
            pk_pkBlendeEingangLoV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkBlendeEingangLoV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V8X14)
        try
        {
            pk_pkBlendeAblassLoV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkBlendeAblassLoV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            pk_pkBlendePatient(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkBlendePatient @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V8X14)
        try
        {
            pk_pkSplitterHiV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkSplitterHiV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V8X14)
        try
        {
            pk_pkWAblassHiV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkWAblassHiV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V8X14)
        try
        {
            pk_pkWZufuhrHiV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkWZufuhrHiV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V8X14)
        try
        {
            pk_pkReduziererHi(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkReduziererHi @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V8X14)
        try
        {
            pk_pkSplitterLoV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkSplitterLoV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V8X14)
        try
        {
            pk_pkWAblassLoV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkWAblassLoV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V8X14)
        try
        {
            pk_pkWZufuhrLoV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkWZufuhrLoV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V8X14)
        try
        {
            pk_pkReduziererLo(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkReduziererLo @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V8X14)
        try
        {
            pk_pkSchlauchEingangHiV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkSchlauchEingangHiV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V8X14)
        try
        {
            pk_pkSchlauchQvHiObenV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkSchlauchQvHiObenV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V8X14)
        try
        {
            pk_pkSchlauchQvHiUntenV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkSchlauchQvHiUntenV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V8X14)
        try
        {
            pk_pkSchlauchAblassHiV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkSchlauchAblassHiV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V8X14)
        try
        {
            pk_pkSchlauchSteigleitungHi814V8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkSchlauchSteigleitungHi814V8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V8X14)
        try
        {
            pk_pkSchlauchSteigleitungHi612V8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkSchlauchSteigleitungHi612V8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V8X14)
        try
        {
            pk_pkSchlauchEingangLoV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkSchlauchEingangLoV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V8X14)
        try
        {
            pk_pkSchlauchQvLoObenV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkSchlauchQvLoObenV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V8X14)
        try
        {
            pk_pkSchlauchQvLoUntenV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkSchlauchQvLoUntenV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V8X14)
        try
        {
            pk_pkSchlauchAblassLoV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkSchlauchAblassLoV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V8X14)
        try
        {
            pk_pkSchlauchSteigleitungLo814V8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkSchlauchSteigleitungLo814V8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V8X14)
        try
        {
            pk_pkSchlauchSteigleitungLo612V8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkSchlauchSteigleitungLo612V8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V6X12)
        try
        {
            pk_pkBlendeAblassHiV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkBlendeAblassHiV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V6X12)
        try
        {
            pk_pkBlendeEingangHiV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkBlendeEingangHiV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V6X12)
        try
        {
            pk_pkBlendeEingangLoV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkBlendeEingangLoV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V6X12)
        try
        {
            pk_pkBlendeAblassLoV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkBlendeAblassLoV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V6X12)
        try
        {
            pk_pkSplitterHiV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkSplitterHiV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V6X12)
        try
        {
            pk_pkWAblassHiV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkWAblassHiV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V6X12)
        try
        {
            pk_pkWZufuhrHiV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkWZufuhrHiV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V6X12)
        try
        {
            pk_pkSplitterLoV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkSplitterLoV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V6X12)
        try
        {
            pk_pkWAblassLoV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkWAblassLoV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V6X12)
        try
        {
            pk_pkWZufuhrLoV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkWZufuhrLoV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V6X12)
        try
        {
            pk_pkSchlauchEingangHiV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkSchlauchEingangHiV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V6X12)
        try
        {
            pk_pkSchlauchQvHiObenV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkSchlauchQvHiObenV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V6X12)
        try
        {
            pk_pkSchlauchQvHiUntenV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkSchlauchQvHiUntenV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V6X12)
        try
        {
            pk_pkSchlauchAblassHiV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkSchlauchAblassHiV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V6X12)
        try
        {
            pk_pkSchlauchSteigleitungHiV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkSchlauchSteigleitungHiV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V6X12)
        try
        {
            pk_pkSchlauchEingangLoV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkSchlauchEingangLoV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V6X12)
        try
        {
            pk_pkSchlauchQvLoObenV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkSchlauchQvLoObenV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V6X12)
        try
        {
            pk_pkSchlauchQvLoUntenV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkSchlauchQvLoUntenV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V6X12)
        try
        {
            pk_pkSchlauchAblassLoV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkSchlauchAblassLoV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenVariante.V6X12)
        try
        {
            pk_pkSchlauchSteigleitungLoV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "pkSchlauchSteigleitungLoV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (size(failed) > 0)
        {
            var msg = "OK: " ~ toString(okCount) ~ " von 111 Teilen. Fehler: ";
            for (var s in failed)
                msg = msg ~ s ~ " || ";
            reportFeatureWarning(context, id, msg);
        }
    });

