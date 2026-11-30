FeatureScript 3112;
import(path : "onshape/std/geometry.fs", version : "3112.0");
// Produktkasten V2 Tandem flach (Schlauch 6x12 / 8x14): erzeugt von build.py aus teile/produktkasten_v2.py (Bibliothek ihht/). Nicht von Hand aendern.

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

function p2_p2WanneL(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2WanneL_a0";
    pgOp(context, A0 + "s0", vector(0, 0, 0) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[151, 50.4], [150.846, 51.961], [150.391, 53.461], [149.652, 54.845], [148.657, 56.057], [147.445, 57.052], [146.061, 57.791], [144.561, 58.246], [143, 58.4], [-143, 58.4], [-144.561, 58.246], [-146.061, 57.791], [-147.445, 57.052], [-148.657, 56.057], [-149.652, 54.845], [-150.391, 53.461], [-150.846, 51.961], [-151, 50.4], [-151, -145.6], [-150.846, -147.161], [-150.391, -148.661], [-149.652, -150.045], [-148.657, -151.257], [-147.445, -152.252], [-146.061, -152.991], [-144.561, -153.446], [-143, -153.6], [143, -153.6], [144.561, -153.446], [146.061, -152.991], [147.445, -152.252], [148.657, -151.257], [149.652, -150.045], [150.391, -148.661], [150.846, -147.161], [151, -145.6]], 128.6);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2WanneL_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2WanneL_c1";
    pgOp(context, C1 + "o0", vector(0, 0, 2.4) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[148.6, 50.4], [148.492, 51.493], [148.174, 52.543], [147.656, 53.511], [146.96, 54.36], [146.111, 55.056], [145.143, 55.574], [144.093, 55.892], [143, 56], [-143, 56], [-144.093, 55.892], [-145.143, 55.574], [-146.111, 55.056], [-146.96, 54.36], [-147.656, 53.511], [-148.174, 52.543], [-148.492, 51.493], [-148.6, 50.4], [-148.6, -145.6], [-148.492, -146.693], [-148.174, -147.743], [-147.656, -148.711], [-146.96, -149.56], [-146.111, -150.256], [-145.143, -150.774], [-144.093, -151.092], [-143, -151.2], [143, -151.2], [144.093, -151.092], [145.143, -150.774], [146.111, -150.256], [146.96, -149.56], [147.656, -148.711], [148.174, -147.743], [148.492, -146.693], [148.6, -145.6]], 127.2);
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2WanneL_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "p2WanneL_a2";
    fCylinder(context, A2 + "s0", { "bottomCenter" : vector(-144.6, -147.2, 1.9) * millimeter, "topCenter" : vector(-144.6, -147.2, 128.6) * millimeter, "radius" : 6.5 * millimeter });
    fCylinder(context, A2 + "s1", { "bottomCenter" : vector(-144.6, 52, 1.9) * millimeter, "topCenter" : vector(-144.6, 52, 128.6) * millimeter, "radius" : 6.5 * millimeter });
    fCylinder(context, A2 + "s2", { "bottomCenter" : vector(144.6, -147.2, 1.9) * millimeter, "topCenter" : vector(144.6, -147.2, 128.6) * millimeter, "radius" : 6.5 * millimeter });
    fCylinder(context, A2 + "s3", { "bottomCenter" : vector(144.6, 52, 1.9) * millimeter, "topCenter" : vector(144.6, 52, 128.6) * millimeter, "radius" : 6.5 * millimeter });
    fCylinder(context, A2 + "s4", { "bottomCenter" : vector(149.1, -46.5, 20.5) * millimeter, "topCenter" : vector(143.6, -46.5, 20.5) * millimeter, "radius" : 3 * millimeter });
    fCylinder(context, A2 + "s5", { "bottomCenter" : vector(149.1, -46.5, 69.5) * millimeter, "topCenter" : vector(143.6, -46.5, 69.5) * millimeter, "radius" : 3 * millimeter });
    fCylinder(context, A2 + "s6", { "bottomCenter" : vector(149.1, 11.5, 20.5) * millimeter, "topCenter" : vector(143.6, 11.5, 20.5) * millimeter, "radius" : 3 * millimeter });
    fCylinder(context, A2 + "s7", { "bottomCenter" : vector(149.1, 11.5, 69.5) * millimeter, "topCenter" : vector(143.6, 11.5, 69.5) * millimeter, "radius" : 3 * millimeter });
    fCylinder(context, A2 + "s8", { "bottomCenter" : vector(-149.1, -44, 17.5) * millimeter, "topCenter" : vector(-143.6, -44, 17.5) * millimeter, "radius" : 3 * millimeter });
    fCylinder(context, A2 + "s9", { "bottomCenter" : vector(-149.1, -44, 66.5) * millimeter, "topCenter" : vector(-143.6, -44, 66.5) * millimeter, "radius" : 3 * millimeter });
    fCylinder(context, A2 + "s10", { "bottomCenter" : vector(-149.1, 14, 17.5) * millimeter, "topCenter" : vector(-143.6, 14, 17.5) * millimeter, "radius" : 3 * millimeter });
    fCylinder(context, A2 + "s11", { "bottomCenter" : vector(-149.1, 14, 66.5) * millimeter, "topCenter" : vector(-143.6, 14, 66.5) * millimeter, "radius" : 3 * millimeter });
    fCuboid(context, A2 + "s12", { "corner1" : vector(124.6, -142.5, 1.9) * millimeter, "corner2" : vector(149.1, -138.5, 20) * millimeter });
    fCuboid(context, A2 + "s13", { "corner1" : vector(124.6, -102.5, 1.9) * millimeter, "corner2" : vector(149.1, -98.5, 20) * millimeter });
    fCuboid(context, A2 + "s14", { "corner1" : vector(124.6, -142.5, 19.99) * millimeter, "corner2" : vector(149.1, -140, 45) * millimeter });
    fCuboid(context, A2 + "s15", { "corner1" : vector(124.6, -101, 19.99) * millimeter, "corner2" : vector(149.1, -98.5, 45) * millimeter });
    fCuboid(context, A2 + "s16", { "corner1" : vector(38.8, -150.2, 1.9) * millimeter, "corner2" : vector(55.2, -143.2, 5.4) * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "p2WanneL_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 3";
    const C3 = id + "p2WanneL_c3";
    fCuboid(context, C3 + "o0", { "corner1" : vector(40, -151.2, 2.4) * millimeter, "corner2" : vector(54, -144.4, 6.4) * millimeter });
    prog[] = "Abziehen Stufe 3";
    cutAll(context, id + "p2WanneL_x3", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), qCreatedBy(C3, EntityType.BODY));
    prog[] = "Körper Stufe 4";
    const A4 = id + "p2WanneL_a4";
    fCuboid(context, A4 + "s0", { "corner1" : vector(56.8, -150.2, 1.9) * millimeter, "corner2" : vector(73.2, -143.2, 5.4) * millimeter });
    prog[] = "Vereinigen Stufe 4";
    unionAll(context, id + "p2WanneL_u4", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 5";
    const C5 = id + "p2WanneL_c5";
    fCuboid(context, C5 + "o0", { "corner1" : vector(58, -151.2, 2.4) * millimeter, "corner2" : vector(72, -144.4, 6.4) * millimeter });
    fCuboid(context, C5 + "o1", { "corner1" : vector(151, -158.6, -1) * millimeter, "corner2" : vector(156, 63.4, 129.6) * millimeter });
    fCuboid(context, C5 + "o2", { "corner1" : vector(-156, -158.6, -1) * millimeter, "corner2" : vector(-151, 63.4, 129.6) * millimeter });
    fCuboid(context, C5 + "o3", { "corner1" : vector(-156, 58.4, -1) * millimeter, "corner2" : vector(156, 63.4, 129.6) * millimeter });
    fCuboid(context, C5 + "o4", { "corner1" : vector(-156, -158.6, -1) * millimeter, "corner2" : vector(156, -153.6, 129.6) * millimeter });
    pgOp(context, C5 + "o5", vector(0, 0, -1) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[-151, -153.6], [-151, -145.6], [-150.846, -147.161], [-150.391, -148.661], [-149.652, -150.045], [-148.657, -151.257], [-147.445, -152.252], [-146.061, -152.991], [-144.561, -153.446], [-143, -153.6]], 130.6);
    pgOp(context, C5 + "o6", vector(0, 0, -1) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[-151, 58.4], [-151, 50.4], [-150.846, 51.961], [-150.391, 53.461], [-149.652, 54.845], [-148.657, 56.057], [-147.445, 57.052], [-146.061, 57.791], [-144.561, 58.246], [-143, 58.4]], 130.6);
    pgOp(context, C5 + "o7", vector(0, 0, -1) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[151, -153.6], [151, -145.6], [150.846, -147.161], [150.391, -148.661], [149.652, -150.045], [148.657, -151.257], [147.445, -152.252], [146.061, -152.991], [144.561, -153.446], [143, -153.6]], 130.6);
    pgOp(context, C5 + "o8", vector(0, 0, -1) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[151, 58.4], [151, 50.4], [150.846, 51.961], [150.391, 53.461], [149.652, 54.845], [148.657, 56.057], [147.445, 57.052], [146.061, 57.791], [144.561, 58.246], [143, 58.4]], 130.6);
    fCylinder(context, C5 + "o9", { "bottomCenter" : vector(-144.6, -147.2, 112.6) * millimeter, "topCenter" : vector(-144.6, -147.2, 129.6) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C5 + "o10", { "bottomCenter" : vector(-144.6, 52, 112.6) * millimeter, "topCenter" : vector(-144.6, 52, 129.6) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C5 + "o11", { "bottomCenter" : vector(144.6, -147.2, 112.6) * millimeter, "topCenter" : vector(144.6, -147.2, 129.6) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C5 + "o12", { "bottomCenter" : vector(144.6, 52, 112.6) * millimeter, "topCenter" : vector(144.6, 52, 129.6) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C5 + "o13", { "bottomCenter" : vector(142.6, -46.5, 20.5) * millimeter, "topCenter" : vector(147.6, -46.5, 20.5) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C5 + "o14", { "bottomCenter" : vector(142.6, -46.5, 69.5) * millimeter, "topCenter" : vector(147.6, -46.5, 69.5) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C5 + "o15", { "bottomCenter" : vector(142.6, 11.5, 20.5) * millimeter, "topCenter" : vector(147.6, 11.5, 20.5) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C5 + "o16", { "bottomCenter" : vector(142.6, 11.5, 69.5) * millimeter, "topCenter" : vector(147.6, 11.5, 69.5) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C5 + "o17", { "bottomCenter" : vector(-142.6, -44, 17.5) * millimeter, "topCenter" : vector(-147.6, -44, 17.5) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C5 + "o18", { "bottomCenter" : vector(-142.6, -44, 66.5) * millimeter, "topCenter" : vector(-147.6, -44, 66.5) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C5 + "o19", { "bottomCenter" : vector(-142.6, 14, 17.5) * millimeter, "topCenter" : vector(-147.6, 14, 17.5) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C5 + "o20", { "bottomCenter" : vector(-142.6, 14, 66.5) * millimeter, "topCenter" : vector(-147.6, 14, 66.5) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C5 + "o21", { "bottomCenter" : vector(-145, -135, -1) * millimeter, "topCenter" : vector(-145, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o22", { "bottomCenter" : vector(-145, -125, -1) * millimeter, "topCenter" : vector(-145, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o23", { "bottomCenter" : vector(-145, -115, -1) * millimeter, "topCenter" : vector(-145, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o24", { "bottomCenter" : vector(-145, -105, -1) * millimeter, "topCenter" : vector(-145, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o25", { "bottomCenter" : vector(-145, -95, -1) * millimeter, "topCenter" : vector(-145, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o26", { "bottomCenter" : vector(-145, -85, -1) * millimeter, "topCenter" : vector(-145, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o27", { "bottomCenter" : vector(-145, -75, -1) * millimeter, "topCenter" : vector(-145, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o28", { "bottomCenter" : vector(-145, -65, -1) * millimeter, "topCenter" : vector(-145, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o29", { "bottomCenter" : vector(-145, -55, -1) * millimeter, "topCenter" : vector(-145, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o30", { "bottomCenter" : vector(-145, -45, -1) * millimeter, "topCenter" : vector(-145, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o31", { "bottomCenter" : vector(-145, -35, -1) * millimeter, "topCenter" : vector(-145, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o32", { "bottomCenter" : vector(-145, -25, -1) * millimeter, "topCenter" : vector(-145, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o33", { "bottomCenter" : vector(-145, -15, -1) * millimeter, "topCenter" : vector(-145, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o34", { "bottomCenter" : vector(-145, -5, -1) * millimeter, "topCenter" : vector(-145, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o35", { "bottomCenter" : vector(-145, 5, -1) * millimeter, "topCenter" : vector(-145, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o36", { "bottomCenter" : vector(-145, 15, -1) * millimeter, "topCenter" : vector(-145, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o37", { "bottomCenter" : vector(-145, 25, -1) * millimeter, "topCenter" : vector(-145, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o38", { "bottomCenter" : vector(-145, 35, -1) * millimeter, "topCenter" : vector(-145, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o39", { "bottomCenter" : vector(-135, -145, -1) * millimeter, "topCenter" : vector(-135, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o40", { "bottomCenter" : vector(-135, -135, -1) * millimeter, "topCenter" : vector(-135, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o41", { "bottomCenter" : vector(-135, -125, -1) * millimeter, "topCenter" : vector(-135, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o42", { "bottomCenter" : vector(-135, -115, -1) * millimeter, "topCenter" : vector(-135, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o43", { "bottomCenter" : vector(-135, -105, -1) * millimeter, "topCenter" : vector(-135, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o44", { "bottomCenter" : vector(-135, -95, -1) * millimeter, "topCenter" : vector(-135, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o45", { "bottomCenter" : vector(-135, -85, -1) * millimeter, "topCenter" : vector(-135, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o46", { "bottomCenter" : vector(-135, -75, -1) * millimeter, "topCenter" : vector(-135, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o47", { "bottomCenter" : vector(-135, -65, -1) * millimeter, "topCenter" : vector(-135, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o48", { "bottomCenter" : vector(-135, -55, -1) * millimeter, "topCenter" : vector(-135, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o49", { "bottomCenter" : vector(-135, -45, -1) * millimeter, "topCenter" : vector(-135, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o50", { "bottomCenter" : vector(-135, -35, -1) * millimeter, "topCenter" : vector(-135, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o51", { "bottomCenter" : vector(-135, -25, -1) * millimeter, "topCenter" : vector(-135, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o52", { "bottomCenter" : vector(-135, -15, -1) * millimeter, "topCenter" : vector(-135, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o53", { "bottomCenter" : vector(-135, -5, -1) * millimeter, "topCenter" : vector(-135, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o54", { "bottomCenter" : vector(-135, 5, -1) * millimeter, "topCenter" : vector(-135, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o55", { "bottomCenter" : vector(-135, 15, -1) * millimeter, "topCenter" : vector(-135, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o56", { "bottomCenter" : vector(-135, 25, -1) * millimeter, "topCenter" : vector(-135, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o57", { "bottomCenter" : vector(-135, 35, -1) * millimeter, "topCenter" : vector(-135, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o58", { "bottomCenter" : vector(-135, 45, -1) * millimeter, "topCenter" : vector(-135, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o59", { "bottomCenter" : vector(-125, -145, -1) * millimeter, "topCenter" : vector(-125, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o60", { "bottomCenter" : vector(-125, -135, -1) * millimeter, "topCenter" : vector(-125, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o61", { "bottomCenter" : vector(-125, -125, -1) * millimeter, "topCenter" : vector(-125, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o62", { "bottomCenter" : vector(-125, -115, -1) * millimeter, "topCenter" : vector(-125, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o63", { "bottomCenter" : vector(-125, -105, -1) * millimeter, "topCenter" : vector(-125, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o64", { "bottomCenter" : vector(-125, -95, -1) * millimeter, "topCenter" : vector(-125, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o65", { "bottomCenter" : vector(-125, -85, -1) * millimeter, "topCenter" : vector(-125, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o66", { "bottomCenter" : vector(-125, -75, -1) * millimeter, "topCenter" : vector(-125, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o67", { "bottomCenter" : vector(-125, -65, -1) * millimeter, "topCenter" : vector(-125, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o68", { "bottomCenter" : vector(-125, -55, -1) * millimeter, "topCenter" : vector(-125, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o69", { "bottomCenter" : vector(-125, -45, -1) * millimeter, "topCenter" : vector(-125, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o70", { "bottomCenter" : vector(-125, -35, -1) * millimeter, "topCenter" : vector(-125, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o71", { "bottomCenter" : vector(-125, -25, -1) * millimeter, "topCenter" : vector(-125, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o72", { "bottomCenter" : vector(-125, -15, -1) * millimeter, "topCenter" : vector(-125, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o73", { "bottomCenter" : vector(-125, -5, -1) * millimeter, "topCenter" : vector(-125, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o74", { "bottomCenter" : vector(-125, 5, -1) * millimeter, "topCenter" : vector(-125, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o75", { "bottomCenter" : vector(-125, 15, -1) * millimeter, "topCenter" : vector(-125, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o76", { "bottomCenter" : vector(-125, 25, -1) * millimeter, "topCenter" : vector(-125, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o77", { "bottomCenter" : vector(-125, 35, -1) * millimeter, "topCenter" : vector(-125, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o78", { "bottomCenter" : vector(-125, 45, -1) * millimeter, "topCenter" : vector(-125, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o79", { "bottomCenter" : vector(-115, -145, -1) * millimeter, "topCenter" : vector(-115, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o80", { "bottomCenter" : vector(-115, -135, -1) * millimeter, "topCenter" : vector(-115, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o81", { "bottomCenter" : vector(-115, -125, -1) * millimeter, "topCenter" : vector(-115, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o82", { "bottomCenter" : vector(-115, -115, -1) * millimeter, "topCenter" : vector(-115, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o83", { "bottomCenter" : vector(-115, -105, -1) * millimeter, "topCenter" : vector(-115, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o84", { "bottomCenter" : vector(-115, -95, -1) * millimeter, "topCenter" : vector(-115, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o85", { "bottomCenter" : vector(-115, -85, -1) * millimeter, "topCenter" : vector(-115, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o86", { "bottomCenter" : vector(-115, -75, -1) * millimeter, "topCenter" : vector(-115, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o87", { "bottomCenter" : vector(-115, -65, -1) * millimeter, "topCenter" : vector(-115, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o88", { "bottomCenter" : vector(-115, -55, -1) * millimeter, "topCenter" : vector(-115, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o89", { "bottomCenter" : vector(-115, -45, -1) * millimeter, "topCenter" : vector(-115, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o90", { "bottomCenter" : vector(-115, -35, -1) * millimeter, "topCenter" : vector(-115, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o91", { "bottomCenter" : vector(-115, -25, -1) * millimeter, "topCenter" : vector(-115, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o92", { "bottomCenter" : vector(-115, -15, -1) * millimeter, "topCenter" : vector(-115, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o93", { "bottomCenter" : vector(-115, -5, -1) * millimeter, "topCenter" : vector(-115, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o94", { "bottomCenter" : vector(-115, 5, -1) * millimeter, "topCenter" : vector(-115, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o95", { "bottomCenter" : vector(-115, 15, -1) * millimeter, "topCenter" : vector(-115, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o96", { "bottomCenter" : vector(-115, 25, -1) * millimeter, "topCenter" : vector(-115, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o97", { "bottomCenter" : vector(-115, 35, -1) * millimeter, "topCenter" : vector(-115, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o98", { "bottomCenter" : vector(-115, 45, -1) * millimeter, "topCenter" : vector(-115, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o99", { "bottomCenter" : vector(-105, -145, -1) * millimeter, "topCenter" : vector(-105, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o100", { "bottomCenter" : vector(-105, -135, -1) * millimeter, "topCenter" : vector(-105, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o101", { "bottomCenter" : vector(-105, -125, -1) * millimeter, "topCenter" : vector(-105, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o102", { "bottomCenter" : vector(-105, -115, -1) * millimeter, "topCenter" : vector(-105, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o103", { "bottomCenter" : vector(-105, -105, -1) * millimeter, "topCenter" : vector(-105, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o104", { "bottomCenter" : vector(-105, -95, -1) * millimeter, "topCenter" : vector(-105, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o105", { "bottomCenter" : vector(-105, -85, -1) * millimeter, "topCenter" : vector(-105, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o106", { "bottomCenter" : vector(-105, -75, -1) * millimeter, "topCenter" : vector(-105, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o107", { "bottomCenter" : vector(-105, -65, -1) * millimeter, "topCenter" : vector(-105, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o108", { "bottomCenter" : vector(-105, -55, -1) * millimeter, "topCenter" : vector(-105, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o109", { "bottomCenter" : vector(-105, -45, -1) * millimeter, "topCenter" : vector(-105, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o110", { "bottomCenter" : vector(-105, -35, -1) * millimeter, "topCenter" : vector(-105, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o111", { "bottomCenter" : vector(-105, -25, -1) * millimeter, "topCenter" : vector(-105, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o112", { "bottomCenter" : vector(-105, -15, -1) * millimeter, "topCenter" : vector(-105, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o113", { "bottomCenter" : vector(-105, -5, -1) * millimeter, "topCenter" : vector(-105, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o114", { "bottomCenter" : vector(-105, 5, -1) * millimeter, "topCenter" : vector(-105, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o115", { "bottomCenter" : vector(-105, 15, -1) * millimeter, "topCenter" : vector(-105, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o116", { "bottomCenter" : vector(-105, 25, -1) * millimeter, "topCenter" : vector(-105, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o117", { "bottomCenter" : vector(-105, 35, -1) * millimeter, "topCenter" : vector(-105, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o118", { "bottomCenter" : vector(-105, 45, -1) * millimeter, "topCenter" : vector(-105, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o119", { "bottomCenter" : vector(-95, -145, -1) * millimeter, "topCenter" : vector(-95, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o120", { "bottomCenter" : vector(-95, -135, -1) * millimeter, "topCenter" : vector(-95, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o121", { "bottomCenter" : vector(-95, -125, -1) * millimeter, "topCenter" : vector(-95, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o122", { "bottomCenter" : vector(-95, -115, -1) * millimeter, "topCenter" : vector(-95, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o123", { "bottomCenter" : vector(-95, -105, -1) * millimeter, "topCenter" : vector(-95, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o124", { "bottomCenter" : vector(-95, -95, -1) * millimeter, "topCenter" : vector(-95, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o125", { "bottomCenter" : vector(-95, -85, -1) * millimeter, "topCenter" : vector(-95, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o126", { "bottomCenter" : vector(-95, -75, -1) * millimeter, "topCenter" : vector(-95, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o127", { "bottomCenter" : vector(-95, -65, -1) * millimeter, "topCenter" : vector(-95, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o128", { "bottomCenter" : vector(-95, -55, -1) * millimeter, "topCenter" : vector(-95, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o129", { "bottomCenter" : vector(-95, -45, -1) * millimeter, "topCenter" : vector(-95, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o130", { "bottomCenter" : vector(-95, -35, -1) * millimeter, "topCenter" : vector(-95, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o131", { "bottomCenter" : vector(-95, -25, -1) * millimeter, "topCenter" : vector(-95, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o132", { "bottomCenter" : vector(-95, -15, -1) * millimeter, "topCenter" : vector(-95, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o133", { "bottomCenter" : vector(-95, -5, -1) * millimeter, "topCenter" : vector(-95, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o134", { "bottomCenter" : vector(-95, 5, -1) * millimeter, "topCenter" : vector(-95, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o135", { "bottomCenter" : vector(-95, 15, -1) * millimeter, "topCenter" : vector(-95, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o136", { "bottomCenter" : vector(-95, 25, -1) * millimeter, "topCenter" : vector(-95, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o137", { "bottomCenter" : vector(-95, 35, -1) * millimeter, "topCenter" : vector(-95, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o138", { "bottomCenter" : vector(-95, 45, -1) * millimeter, "topCenter" : vector(-95, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o139", { "bottomCenter" : vector(-85, -145, -1) * millimeter, "topCenter" : vector(-85, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o140", { "bottomCenter" : vector(-85, -135, -1) * millimeter, "topCenter" : vector(-85, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o141", { "bottomCenter" : vector(-85, -125, -1) * millimeter, "topCenter" : vector(-85, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o142", { "bottomCenter" : vector(-85, -115, -1) * millimeter, "topCenter" : vector(-85, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o143", { "bottomCenter" : vector(-85, -105, -1) * millimeter, "topCenter" : vector(-85, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o144", { "bottomCenter" : vector(-85, -95, -1) * millimeter, "topCenter" : vector(-85, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o145", { "bottomCenter" : vector(-85, -85, -1) * millimeter, "topCenter" : vector(-85, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o146", { "bottomCenter" : vector(-85, -75, -1) * millimeter, "topCenter" : vector(-85, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o147", { "bottomCenter" : vector(-85, -65, -1) * millimeter, "topCenter" : vector(-85, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o148", { "bottomCenter" : vector(-85, -55, -1) * millimeter, "topCenter" : vector(-85, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o149", { "bottomCenter" : vector(-85, -45, -1) * millimeter, "topCenter" : vector(-85, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o150", { "bottomCenter" : vector(-85, -35, -1) * millimeter, "topCenter" : vector(-85, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o151", { "bottomCenter" : vector(-85, -25, -1) * millimeter, "topCenter" : vector(-85, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o152", { "bottomCenter" : vector(-85, -15, -1) * millimeter, "topCenter" : vector(-85, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o153", { "bottomCenter" : vector(-85, -5, -1) * millimeter, "topCenter" : vector(-85, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o154", { "bottomCenter" : vector(-85, 5, -1) * millimeter, "topCenter" : vector(-85, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o155", { "bottomCenter" : vector(-85, 15, -1) * millimeter, "topCenter" : vector(-85, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o156", { "bottomCenter" : vector(-85, 25, -1) * millimeter, "topCenter" : vector(-85, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o157", { "bottomCenter" : vector(-85, 35, -1) * millimeter, "topCenter" : vector(-85, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o158", { "bottomCenter" : vector(-85, 45, -1) * millimeter, "topCenter" : vector(-85, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o159", { "bottomCenter" : vector(-75, -145, -1) * millimeter, "topCenter" : vector(-75, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o160", { "bottomCenter" : vector(-75, -135, -1) * millimeter, "topCenter" : vector(-75, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o161", { "bottomCenter" : vector(-75, -125, -1) * millimeter, "topCenter" : vector(-75, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o162", { "bottomCenter" : vector(-75, -115, -1) * millimeter, "topCenter" : vector(-75, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o163", { "bottomCenter" : vector(-75, -105, -1) * millimeter, "topCenter" : vector(-75, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o164", { "bottomCenter" : vector(-75, -95, -1) * millimeter, "topCenter" : vector(-75, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o165", { "bottomCenter" : vector(-75, -85, -1) * millimeter, "topCenter" : vector(-75, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o166", { "bottomCenter" : vector(-75, -75, -1) * millimeter, "topCenter" : vector(-75, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o167", { "bottomCenter" : vector(-75, -65, -1) * millimeter, "topCenter" : vector(-75, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o168", { "bottomCenter" : vector(-75, -55, -1) * millimeter, "topCenter" : vector(-75, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o169", { "bottomCenter" : vector(-75, -45, -1) * millimeter, "topCenter" : vector(-75, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o170", { "bottomCenter" : vector(-75, -35, -1) * millimeter, "topCenter" : vector(-75, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o171", { "bottomCenter" : vector(-75, -25, -1) * millimeter, "topCenter" : vector(-75, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o172", { "bottomCenter" : vector(-75, -15, -1) * millimeter, "topCenter" : vector(-75, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o173", { "bottomCenter" : vector(-75, -5, -1) * millimeter, "topCenter" : vector(-75, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o174", { "bottomCenter" : vector(-75, 5, -1) * millimeter, "topCenter" : vector(-75, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o175", { "bottomCenter" : vector(-75, 15, -1) * millimeter, "topCenter" : vector(-75, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o176", { "bottomCenter" : vector(-75, 25, -1) * millimeter, "topCenter" : vector(-75, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o177", { "bottomCenter" : vector(-75, 35, -1) * millimeter, "topCenter" : vector(-75, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o178", { "bottomCenter" : vector(-75, 45, -1) * millimeter, "topCenter" : vector(-75, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o179", { "bottomCenter" : vector(-65, -145, -1) * millimeter, "topCenter" : vector(-65, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o180", { "bottomCenter" : vector(-65, -135, -1) * millimeter, "topCenter" : vector(-65, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o181", { "bottomCenter" : vector(-65, -125, -1) * millimeter, "topCenter" : vector(-65, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o182", { "bottomCenter" : vector(-65, -115, -1) * millimeter, "topCenter" : vector(-65, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o183", { "bottomCenter" : vector(-65, -105, -1) * millimeter, "topCenter" : vector(-65, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o184", { "bottomCenter" : vector(-65, -95, -1) * millimeter, "topCenter" : vector(-65, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o185", { "bottomCenter" : vector(-65, -85, -1) * millimeter, "topCenter" : vector(-65, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o186", { "bottomCenter" : vector(-65, -75, -1) * millimeter, "topCenter" : vector(-65, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o187", { "bottomCenter" : vector(-65, -65, -1) * millimeter, "topCenter" : vector(-65, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o188", { "bottomCenter" : vector(-65, -55, -1) * millimeter, "topCenter" : vector(-65, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o189", { "bottomCenter" : vector(-65, -45, -1) * millimeter, "topCenter" : vector(-65, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o190", { "bottomCenter" : vector(-65, -35, -1) * millimeter, "topCenter" : vector(-65, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o191", { "bottomCenter" : vector(-65, -25, -1) * millimeter, "topCenter" : vector(-65, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o192", { "bottomCenter" : vector(-65, -15, -1) * millimeter, "topCenter" : vector(-65, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o193", { "bottomCenter" : vector(-65, -5, -1) * millimeter, "topCenter" : vector(-65, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o194", { "bottomCenter" : vector(-65, 5, -1) * millimeter, "topCenter" : vector(-65, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o195", { "bottomCenter" : vector(-65, 15, -1) * millimeter, "topCenter" : vector(-65, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o196", { "bottomCenter" : vector(-65, 25, -1) * millimeter, "topCenter" : vector(-65, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o197", { "bottomCenter" : vector(-65, 35, -1) * millimeter, "topCenter" : vector(-65, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o198", { "bottomCenter" : vector(-65, 45, -1) * millimeter, "topCenter" : vector(-65, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o199", { "bottomCenter" : vector(-55, -145, -1) * millimeter, "topCenter" : vector(-55, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o200", { "bottomCenter" : vector(-55, -135, -1) * millimeter, "topCenter" : vector(-55, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o201", { "bottomCenter" : vector(-55, -125, -1) * millimeter, "topCenter" : vector(-55, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o202", { "bottomCenter" : vector(-55, -115, -1) * millimeter, "topCenter" : vector(-55, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o203", { "bottomCenter" : vector(-55, -105, -1) * millimeter, "topCenter" : vector(-55, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o204", { "bottomCenter" : vector(-55, -95, -1) * millimeter, "topCenter" : vector(-55, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o205", { "bottomCenter" : vector(-55, -85, -1) * millimeter, "topCenter" : vector(-55, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o206", { "bottomCenter" : vector(-55, -75, -1) * millimeter, "topCenter" : vector(-55, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o207", { "bottomCenter" : vector(-55, -65, -1) * millimeter, "topCenter" : vector(-55, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o208", { "bottomCenter" : vector(-55, -55, -1) * millimeter, "topCenter" : vector(-55, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o209", { "bottomCenter" : vector(-55, -45, -1) * millimeter, "topCenter" : vector(-55, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o210", { "bottomCenter" : vector(-55, -35, -1) * millimeter, "topCenter" : vector(-55, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o211", { "bottomCenter" : vector(-55, -25, -1) * millimeter, "topCenter" : vector(-55, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o212", { "bottomCenter" : vector(-55, -15, -1) * millimeter, "topCenter" : vector(-55, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o213", { "bottomCenter" : vector(-55, -5, -1) * millimeter, "topCenter" : vector(-55, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o214", { "bottomCenter" : vector(-55, 5, -1) * millimeter, "topCenter" : vector(-55, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o215", { "bottomCenter" : vector(-55, 15, -1) * millimeter, "topCenter" : vector(-55, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o216", { "bottomCenter" : vector(-55, 25, -1) * millimeter, "topCenter" : vector(-55, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o217", { "bottomCenter" : vector(-55, 35, -1) * millimeter, "topCenter" : vector(-55, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o218", { "bottomCenter" : vector(-55, 45, -1) * millimeter, "topCenter" : vector(-55, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o219", { "bottomCenter" : vector(-45, -145, -1) * millimeter, "topCenter" : vector(-45, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o220", { "bottomCenter" : vector(-45, -135, -1) * millimeter, "topCenter" : vector(-45, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o221", { "bottomCenter" : vector(-45, -125, -1) * millimeter, "topCenter" : vector(-45, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o222", { "bottomCenter" : vector(-45, -115, -1) * millimeter, "topCenter" : vector(-45, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o223", { "bottomCenter" : vector(-45, -105, -1) * millimeter, "topCenter" : vector(-45, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o224", { "bottomCenter" : vector(-45, -95, -1) * millimeter, "topCenter" : vector(-45, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o225", { "bottomCenter" : vector(-45, -85, -1) * millimeter, "topCenter" : vector(-45, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o226", { "bottomCenter" : vector(-45, -75, -1) * millimeter, "topCenter" : vector(-45, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o227", { "bottomCenter" : vector(-45, -65, -1) * millimeter, "topCenter" : vector(-45, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o228", { "bottomCenter" : vector(-45, -55, -1) * millimeter, "topCenter" : vector(-45, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o229", { "bottomCenter" : vector(-45, -45, -1) * millimeter, "topCenter" : vector(-45, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o230", { "bottomCenter" : vector(-45, -35, -1) * millimeter, "topCenter" : vector(-45, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o231", { "bottomCenter" : vector(-45, -25, -1) * millimeter, "topCenter" : vector(-45, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o232", { "bottomCenter" : vector(-45, -15, -1) * millimeter, "topCenter" : vector(-45, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o233", { "bottomCenter" : vector(-45, -5, -1) * millimeter, "topCenter" : vector(-45, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o234", { "bottomCenter" : vector(-45, 5, -1) * millimeter, "topCenter" : vector(-45, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o235", { "bottomCenter" : vector(-45, 15, -1) * millimeter, "topCenter" : vector(-45, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o236", { "bottomCenter" : vector(-45, 25, -1) * millimeter, "topCenter" : vector(-45, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o237", { "bottomCenter" : vector(-45, 35, -1) * millimeter, "topCenter" : vector(-45, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o238", { "bottomCenter" : vector(-45, 45, -1) * millimeter, "topCenter" : vector(-45, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o239", { "bottomCenter" : vector(-35, -145, -1) * millimeter, "topCenter" : vector(-35, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o240", { "bottomCenter" : vector(-35, -135, -1) * millimeter, "topCenter" : vector(-35, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o241", { "bottomCenter" : vector(-35, -125, -1) * millimeter, "topCenter" : vector(-35, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o242", { "bottomCenter" : vector(-35, -115, -1) * millimeter, "topCenter" : vector(-35, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o243", { "bottomCenter" : vector(-35, -105, -1) * millimeter, "topCenter" : vector(-35, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o244", { "bottomCenter" : vector(-35, -95, -1) * millimeter, "topCenter" : vector(-35, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o245", { "bottomCenter" : vector(-35, -85, -1) * millimeter, "topCenter" : vector(-35, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o246", { "bottomCenter" : vector(-35, -75, -1) * millimeter, "topCenter" : vector(-35, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o247", { "bottomCenter" : vector(-35, -65, -1) * millimeter, "topCenter" : vector(-35, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o248", { "bottomCenter" : vector(-35, -55, -1) * millimeter, "topCenter" : vector(-35, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o249", { "bottomCenter" : vector(-35, -45, -1) * millimeter, "topCenter" : vector(-35, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o250", { "bottomCenter" : vector(-35, -35, -1) * millimeter, "topCenter" : vector(-35, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o251", { "bottomCenter" : vector(-35, -25, -1) * millimeter, "topCenter" : vector(-35, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o252", { "bottomCenter" : vector(-35, -15, -1) * millimeter, "topCenter" : vector(-35, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o253", { "bottomCenter" : vector(-35, -5, -1) * millimeter, "topCenter" : vector(-35, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o254", { "bottomCenter" : vector(-35, 5, -1) * millimeter, "topCenter" : vector(-35, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o255", { "bottomCenter" : vector(-35, 15, -1) * millimeter, "topCenter" : vector(-35, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o256", { "bottomCenter" : vector(-35, 25, -1) * millimeter, "topCenter" : vector(-35, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o257", { "bottomCenter" : vector(-35, 35, -1) * millimeter, "topCenter" : vector(-35, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o258", { "bottomCenter" : vector(-35, 45, -1) * millimeter, "topCenter" : vector(-35, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o259", { "bottomCenter" : vector(-25, -145, -1) * millimeter, "topCenter" : vector(-25, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o260", { "bottomCenter" : vector(-25, -135, -1) * millimeter, "topCenter" : vector(-25, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o261", { "bottomCenter" : vector(-25, -125, -1) * millimeter, "topCenter" : vector(-25, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o262", { "bottomCenter" : vector(-25, -115, -1) * millimeter, "topCenter" : vector(-25, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o263", { "bottomCenter" : vector(-25, -105, -1) * millimeter, "topCenter" : vector(-25, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o264", { "bottomCenter" : vector(-25, -95, -1) * millimeter, "topCenter" : vector(-25, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o265", { "bottomCenter" : vector(-25, -85, -1) * millimeter, "topCenter" : vector(-25, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o266", { "bottomCenter" : vector(-25, -75, -1) * millimeter, "topCenter" : vector(-25, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o267", { "bottomCenter" : vector(-25, -65, -1) * millimeter, "topCenter" : vector(-25, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o268", { "bottomCenter" : vector(-25, -55, -1) * millimeter, "topCenter" : vector(-25, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o269", { "bottomCenter" : vector(-25, -45, -1) * millimeter, "topCenter" : vector(-25, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o270", { "bottomCenter" : vector(-25, -35, -1) * millimeter, "topCenter" : vector(-25, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o271", { "bottomCenter" : vector(-25, -25, -1) * millimeter, "topCenter" : vector(-25, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o272", { "bottomCenter" : vector(-25, -15, -1) * millimeter, "topCenter" : vector(-25, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o273", { "bottomCenter" : vector(-25, -5, -1) * millimeter, "topCenter" : vector(-25, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o274", { "bottomCenter" : vector(-25, 5, -1) * millimeter, "topCenter" : vector(-25, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o275", { "bottomCenter" : vector(-25, 15, -1) * millimeter, "topCenter" : vector(-25, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o276", { "bottomCenter" : vector(-25, 25, -1) * millimeter, "topCenter" : vector(-25, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o277", { "bottomCenter" : vector(-25, 35, -1) * millimeter, "topCenter" : vector(-25, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o278", { "bottomCenter" : vector(-25, 45, -1) * millimeter, "topCenter" : vector(-25, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o279", { "bottomCenter" : vector(-15, -145, -1) * millimeter, "topCenter" : vector(-15, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o280", { "bottomCenter" : vector(-15, -135, -1) * millimeter, "topCenter" : vector(-15, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o281", { "bottomCenter" : vector(-15, -125, -1) * millimeter, "topCenter" : vector(-15, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o282", { "bottomCenter" : vector(-15, -115, -1) * millimeter, "topCenter" : vector(-15, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o283", { "bottomCenter" : vector(-15, -105, -1) * millimeter, "topCenter" : vector(-15, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o284", { "bottomCenter" : vector(-15, -95, -1) * millimeter, "topCenter" : vector(-15, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o285", { "bottomCenter" : vector(-15, -85, -1) * millimeter, "topCenter" : vector(-15, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o286", { "bottomCenter" : vector(-15, -75, -1) * millimeter, "topCenter" : vector(-15, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o287", { "bottomCenter" : vector(-15, -65, -1) * millimeter, "topCenter" : vector(-15, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o288", { "bottomCenter" : vector(-15, -55, -1) * millimeter, "topCenter" : vector(-15, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o289", { "bottomCenter" : vector(-15, -45, -1) * millimeter, "topCenter" : vector(-15, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o290", { "bottomCenter" : vector(-15, -35, -1) * millimeter, "topCenter" : vector(-15, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o291", { "bottomCenter" : vector(-15, -25, -1) * millimeter, "topCenter" : vector(-15, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o292", { "bottomCenter" : vector(-15, -15, -1) * millimeter, "topCenter" : vector(-15, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o293", { "bottomCenter" : vector(-15, -5, -1) * millimeter, "topCenter" : vector(-15, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o294", { "bottomCenter" : vector(-15, 5, -1) * millimeter, "topCenter" : vector(-15, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o295", { "bottomCenter" : vector(-15, 15, -1) * millimeter, "topCenter" : vector(-15, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o296", { "bottomCenter" : vector(-15, 25, -1) * millimeter, "topCenter" : vector(-15, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o297", { "bottomCenter" : vector(-15, 35, -1) * millimeter, "topCenter" : vector(-15, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o298", { "bottomCenter" : vector(-15, 45, -1) * millimeter, "topCenter" : vector(-15, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o299", { "bottomCenter" : vector(-5, -145, -1) * millimeter, "topCenter" : vector(-5, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o300", { "bottomCenter" : vector(-5, -135, -1) * millimeter, "topCenter" : vector(-5, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o301", { "bottomCenter" : vector(-5, -125, -1) * millimeter, "topCenter" : vector(-5, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o302", { "bottomCenter" : vector(-5, -115, -1) * millimeter, "topCenter" : vector(-5, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o303", { "bottomCenter" : vector(-5, -105, -1) * millimeter, "topCenter" : vector(-5, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o304", { "bottomCenter" : vector(-5, -95, -1) * millimeter, "topCenter" : vector(-5, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o305", { "bottomCenter" : vector(-5, -85, -1) * millimeter, "topCenter" : vector(-5, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o306", { "bottomCenter" : vector(-5, -75, -1) * millimeter, "topCenter" : vector(-5, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o307", { "bottomCenter" : vector(-5, -65, -1) * millimeter, "topCenter" : vector(-5, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o308", { "bottomCenter" : vector(-5, -55, -1) * millimeter, "topCenter" : vector(-5, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o309", { "bottomCenter" : vector(-5, -45, -1) * millimeter, "topCenter" : vector(-5, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o310", { "bottomCenter" : vector(-5, -35, -1) * millimeter, "topCenter" : vector(-5, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o311", { "bottomCenter" : vector(-5, -25, -1) * millimeter, "topCenter" : vector(-5, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o312", { "bottomCenter" : vector(-5, -15, -1) * millimeter, "topCenter" : vector(-5, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o313", { "bottomCenter" : vector(-5, -5, -1) * millimeter, "topCenter" : vector(-5, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o314", { "bottomCenter" : vector(-5, 5, -1) * millimeter, "topCenter" : vector(-5, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o315", { "bottomCenter" : vector(-5, 15, -1) * millimeter, "topCenter" : vector(-5, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o316", { "bottomCenter" : vector(-5, 25, -1) * millimeter, "topCenter" : vector(-5, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o317", { "bottomCenter" : vector(-5, 35, -1) * millimeter, "topCenter" : vector(-5, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o318", { "bottomCenter" : vector(-5, 45, -1) * millimeter, "topCenter" : vector(-5, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o319", { "bottomCenter" : vector(15, -145, -1) * millimeter, "topCenter" : vector(15, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o320", { "bottomCenter" : vector(15, -135, -1) * millimeter, "topCenter" : vector(15, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o321", { "bottomCenter" : vector(15, -125, -1) * millimeter, "topCenter" : vector(15, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o322", { "bottomCenter" : vector(15, -115, -1) * millimeter, "topCenter" : vector(15, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o323", { "bottomCenter" : vector(15, -105, -1) * millimeter, "topCenter" : vector(15, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o324", { "bottomCenter" : vector(15, -95, -1) * millimeter, "topCenter" : vector(15, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o325", { "bottomCenter" : vector(15, -85, -1) * millimeter, "topCenter" : vector(15, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o326", { "bottomCenter" : vector(15, -75, -1) * millimeter, "topCenter" : vector(15, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o327", { "bottomCenter" : vector(15, -65, -1) * millimeter, "topCenter" : vector(15, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o328", { "bottomCenter" : vector(15, -55, -1) * millimeter, "topCenter" : vector(15, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o329", { "bottomCenter" : vector(15, -45, -1) * millimeter, "topCenter" : vector(15, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o330", { "bottomCenter" : vector(15, -35, -1) * millimeter, "topCenter" : vector(15, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o331", { "bottomCenter" : vector(15, -25, -1) * millimeter, "topCenter" : vector(15, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o332", { "bottomCenter" : vector(15, -15, -1) * millimeter, "topCenter" : vector(15, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o333", { "bottomCenter" : vector(15, -5, -1) * millimeter, "topCenter" : vector(15, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o334", { "bottomCenter" : vector(15, 5, -1) * millimeter, "topCenter" : vector(15, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o335", { "bottomCenter" : vector(15, 15, -1) * millimeter, "topCenter" : vector(15, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o336", { "bottomCenter" : vector(15, 25, -1) * millimeter, "topCenter" : vector(15, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o337", { "bottomCenter" : vector(15, 35, -1) * millimeter, "topCenter" : vector(15, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o338", { "bottomCenter" : vector(15, 45, -1) * millimeter, "topCenter" : vector(15, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o339", { "bottomCenter" : vector(25, -145, -1) * millimeter, "topCenter" : vector(25, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o340", { "bottomCenter" : vector(25, -135, -1) * millimeter, "topCenter" : vector(25, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o341", { "bottomCenter" : vector(25, -125, -1) * millimeter, "topCenter" : vector(25, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o342", { "bottomCenter" : vector(25, -115, -1) * millimeter, "topCenter" : vector(25, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o343", { "bottomCenter" : vector(25, -105, -1) * millimeter, "topCenter" : vector(25, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o344", { "bottomCenter" : vector(25, -95, -1) * millimeter, "topCenter" : vector(25, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o345", { "bottomCenter" : vector(25, -85, -1) * millimeter, "topCenter" : vector(25, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o346", { "bottomCenter" : vector(25, -75, -1) * millimeter, "topCenter" : vector(25, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o347", { "bottomCenter" : vector(25, -65, -1) * millimeter, "topCenter" : vector(25, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o348", { "bottomCenter" : vector(25, -55, -1) * millimeter, "topCenter" : vector(25, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o349", { "bottomCenter" : vector(25, -45, -1) * millimeter, "topCenter" : vector(25, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o350", { "bottomCenter" : vector(25, -35, -1) * millimeter, "topCenter" : vector(25, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o351", { "bottomCenter" : vector(25, -25, -1) * millimeter, "topCenter" : vector(25, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o352", { "bottomCenter" : vector(25, -15, -1) * millimeter, "topCenter" : vector(25, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o353", { "bottomCenter" : vector(25, -5, -1) * millimeter, "topCenter" : vector(25, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o354", { "bottomCenter" : vector(25, 5, -1) * millimeter, "topCenter" : vector(25, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o355", { "bottomCenter" : vector(25, 15, -1) * millimeter, "topCenter" : vector(25, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o356", { "bottomCenter" : vector(25, 25, -1) * millimeter, "topCenter" : vector(25, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o357", { "bottomCenter" : vector(25, 35, -1) * millimeter, "topCenter" : vector(25, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o358", { "bottomCenter" : vector(25, 45, -1) * millimeter, "topCenter" : vector(25, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o359", { "bottomCenter" : vector(35, -145, -1) * millimeter, "topCenter" : vector(35, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o360", { "bottomCenter" : vector(35, -135, -1) * millimeter, "topCenter" : vector(35, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o361", { "bottomCenter" : vector(35, -125, -1) * millimeter, "topCenter" : vector(35, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o362", { "bottomCenter" : vector(35, -115, -1) * millimeter, "topCenter" : vector(35, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o363", { "bottomCenter" : vector(35, -105, -1) * millimeter, "topCenter" : vector(35, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o364", { "bottomCenter" : vector(35, -95, -1) * millimeter, "topCenter" : vector(35, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o365", { "bottomCenter" : vector(35, -85, -1) * millimeter, "topCenter" : vector(35, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o366", { "bottomCenter" : vector(35, -75, -1) * millimeter, "topCenter" : vector(35, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o367", { "bottomCenter" : vector(35, -65, -1) * millimeter, "topCenter" : vector(35, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o368", { "bottomCenter" : vector(35, -55, -1) * millimeter, "topCenter" : vector(35, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o369", { "bottomCenter" : vector(35, -45, -1) * millimeter, "topCenter" : vector(35, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o370", { "bottomCenter" : vector(35, -35, -1) * millimeter, "topCenter" : vector(35, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o371", { "bottomCenter" : vector(35, -25, -1) * millimeter, "topCenter" : vector(35, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o372", { "bottomCenter" : vector(35, -15, -1) * millimeter, "topCenter" : vector(35, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o373", { "bottomCenter" : vector(35, -5, -1) * millimeter, "topCenter" : vector(35, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o374", { "bottomCenter" : vector(35, 5, -1) * millimeter, "topCenter" : vector(35, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o375", { "bottomCenter" : vector(35, 15, -1) * millimeter, "topCenter" : vector(35, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o376", { "bottomCenter" : vector(35, 25, -1) * millimeter, "topCenter" : vector(35, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o377", { "bottomCenter" : vector(35, 35, -1) * millimeter, "topCenter" : vector(35, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o378", { "bottomCenter" : vector(35, 45, -1) * millimeter, "topCenter" : vector(35, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o379", { "bottomCenter" : vector(45, -145, -1) * millimeter, "topCenter" : vector(45, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o380", { "bottomCenter" : vector(45, -135, -1) * millimeter, "topCenter" : vector(45, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o381", { "bottomCenter" : vector(45, -125, -1) * millimeter, "topCenter" : vector(45, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o382", { "bottomCenter" : vector(45, -115, -1) * millimeter, "topCenter" : vector(45, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o383", { "bottomCenter" : vector(45, -105, -1) * millimeter, "topCenter" : vector(45, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o384", { "bottomCenter" : vector(45, -95, -1) * millimeter, "topCenter" : vector(45, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o385", { "bottomCenter" : vector(45, -85, -1) * millimeter, "topCenter" : vector(45, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o386", { "bottomCenter" : vector(45, -75, -1) * millimeter, "topCenter" : vector(45, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o387", { "bottomCenter" : vector(45, -65, -1) * millimeter, "topCenter" : vector(45, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o388", { "bottomCenter" : vector(45, -55, -1) * millimeter, "topCenter" : vector(45, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o389", { "bottomCenter" : vector(45, -45, -1) * millimeter, "topCenter" : vector(45, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o390", { "bottomCenter" : vector(45, -35, -1) * millimeter, "topCenter" : vector(45, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o391", { "bottomCenter" : vector(45, -25, -1) * millimeter, "topCenter" : vector(45, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o392", { "bottomCenter" : vector(45, -15, -1) * millimeter, "topCenter" : vector(45, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o393", { "bottomCenter" : vector(45, -5, -1) * millimeter, "topCenter" : vector(45, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o394", { "bottomCenter" : vector(45, 5, -1) * millimeter, "topCenter" : vector(45, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o395", { "bottomCenter" : vector(45, 15, -1) * millimeter, "topCenter" : vector(45, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o396", { "bottomCenter" : vector(45, 25, -1) * millimeter, "topCenter" : vector(45, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o397", { "bottomCenter" : vector(45, 35, -1) * millimeter, "topCenter" : vector(45, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o398", { "bottomCenter" : vector(45, 45, -1) * millimeter, "topCenter" : vector(45, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o399", { "bottomCenter" : vector(55, -145, -1) * millimeter, "topCenter" : vector(55, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o400", { "bottomCenter" : vector(55, -135, -1) * millimeter, "topCenter" : vector(55, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o401", { "bottomCenter" : vector(55, -125, -1) * millimeter, "topCenter" : vector(55, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o402", { "bottomCenter" : vector(55, -115, -1) * millimeter, "topCenter" : vector(55, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o403", { "bottomCenter" : vector(55, -105, -1) * millimeter, "topCenter" : vector(55, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o404", { "bottomCenter" : vector(55, -95, -1) * millimeter, "topCenter" : vector(55, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o405", { "bottomCenter" : vector(55, -85, -1) * millimeter, "topCenter" : vector(55, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o406", { "bottomCenter" : vector(55, -75, -1) * millimeter, "topCenter" : vector(55, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o407", { "bottomCenter" : vector(55, -65, -1) * millimeter, "topCenter" : vector(55, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o408", { "bottomCenter" : vector(55, -55, -1) * millimeter, "topCenter" : vector(55, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o409", { "bottomCenter" : vector(55, -45, -1) * millimeter, "topCenter" : vector(55, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o410", { "bottomCenter" : vector(55, -35, -1) * millimeter, "topCenter" : vector(55, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o411", { "bottomCenter" : vector(55, -25, -1) * millimeter, "topCenter" : vector(55, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o412", { "bottomCenter" : vector(55, -15, -1) * millimeter, "topCenter" : vector(55, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o413", { "bottomCenter" : vector(55, -5, -1) * millimeter, "topCenter" : vector(55, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o414", { "bottomCenter" : vector(55, 5, -1) * millimeter, "topCenter" : vector(55, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o415", { "bottomCenter" : vector(55, 15, -1) * millimeter, "topCenter" : vector(55, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o416", { "bottomCenter" : vector(55, 25, -1) * millimeter, "topCenter" : vector(55, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o417", { "bottomCenter" : vector(55, 35, -1) * millimeter, "topCenter" : vector(55, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o418", { "bottomCenter" : vector(55, 45, -1) * millimeter, "topCenter" : vector(55, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o419", { "bottomCenter" : vector(65, -145, -1) * millimeter, "topCenter" : vector(65, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o420", { "bottomCenter" : vector(65, -135, -1) * millimeter, "topCenter" : vector(65, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o421", { "bottomCenter" : vector(65, -125, -1) * millimeter, "topCenter" : vector(65, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o422", { "bottomCenter" : vector(65, -115, -1) * millimeter, "topCenter" : vector(65, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o423", { "bottomCenter" : vector(65, -105, -1) * millimeter, "topCenter" : vector(65, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o424", { "bottomCenter" : vector(65, -95, -1) * millimeter, "topCenter" : vector(65, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o425", { "bottomCenter" : vector(65, -85, -1) * millimeter, "topCenter" : vector(65, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o426", { "bottomCenter" : vector(65, -75, -1) * millimeter, "topCenter" : vector(65, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o427", { "bottomCenter" : vector(65, -65, -1) * millimeter, "topCenter" : vector(65, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o428", { "bottomCenter" : vector(65, -55, -1) * millimeter, "topCenter" : vector(65, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o429", { "bottomCenter" : vector(65, -45, -1) * millimeter, "topCenter" : vector(65, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o430", { "bottomCenter" : vector(65, -35, -1) * millimeter, "topCenter" : vector(65, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o431", { "bottomCenter" : vector(65, -25, -1) * millimeter, "topCenter" : vector(65, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o432", { "bottomCenter" : vector(65, -15, -1) * millimeter, "topCenter" : vector(65, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o433", { "bottomCenter" : vector(65, -5, -1) * millimeter, "topCenter" : vector(65, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o434", { "bottomCenter" : vector(65, 5, -1) * millimeter, "topCenter" : vector(65, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o435", { "bottomCenter" : vector(65, 15, -1) * millimeter, "topCenter" : vector(65, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o436", { "bottomCenter" : vector(65, 25, -1) * millimeter, "topCenter" : vector(65, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o437", { "bottomCenter" : vector(65, 35, -1) * millimeter, "topCenter" : vector(65, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o438", { "bottomCenter" : vector(65, 45, -1) * millimeter, "topCenter" : vector(65, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o439", { "bottomCenter" : vector(75, -145, -1) * millimeter, "topCenter" : vector(75, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o440", { "bottomCenter" : vector(75, -135, -1) * millimeter, "topCenter" : vector(75, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o441", { "bottomCenter" : vector(75, -125, -1) * millimeter, "topCenter" : vector(75, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o442", { "bottomCenter" : vector(75, -115, -1) * millimeter, "topCenter" : vector(75, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o443", { "bottomCenter" : vector(75, -105, -1) * millimeter, "topCenter" : vector(75, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o444", { "bottomCenter" : vector(75, -95, -1) * millimeter, "topCenter" : vector(75, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o445", { "bottomCenter" : vector(75, -85, -1) * millimeter, "topCenter" : vector(75, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o446", { "bottomCenter" : vector(75, -75, -1) * millimeter, "topCenter" : vector(75, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o447", { "bottomCenter" : vector(75, -65, -1) * millimeter, "topCenter" : vector(75, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o448", { "bottomCenter" : vector(75, -55, -1) * millimeter, "topCenter" : vector(75, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o449", { "bottomCenter" : vector(75, -45, -1) * millimeter, "topCenter" : vector(75, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o450", { "bottomCenter" : vector(75, -35, -1) * millimeter, "topCenter" : vector(75, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o451", { "bottomCenter" : vector(75, -25, -1) * millimeter, "topCenter" : vector(75, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o452", { "bottomCenter" : vector(75, -15, -1) * millimeter, "topCenter" : vector(75, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o453", { "bottomCenter" : vector(75, -5, -1) * millimeter, "topCenter" : vector(75, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o454", { "bottomCenter" : vector(75, 5, -1) * millimeter, "topCenter" : vector(75, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o455", { "bottomCenter" : vector(75, 15, -1) * millimeter, "topCenter" : vector(75, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o456", { "bottomCenter" : vector(75, 25, -1) * millimeter, "topCenter" : vector(75, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o457", { "bottomCenter" : vector(75, 35, -1) * millimeter, "topCenter" : vector(75, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o458", { "bottomCenter" : vector(75, 45, -1) * millimeter, "topCenter" : vector(75, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o459", { "bottomCenter" : vector(85, -145, -1) * millimeter, "topCenter" : vector(85, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o460", { "bottomCenter" : vector(85, -135, -1) * millimeter, "topCenter" : vector(85, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o461", { "bottomCenter" : vector(85, -125, -1) * millimeter, "topCenter" : vector(85, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o462", { "bottomCenter" : vector(85, -115, -1) * millimeter, "topCenter" : vector(85, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o463", { "bottomCenter" : vector(85, -105, -1) * millimeter, "topCenter" : vector(85, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o464", { "bottomCenter" : vector(85, -95, -1) * millimeter, "topCenter" : vector(85, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o465", { "bottomCenter" : vector(85, -85, -1) * millimeter, "topCenter" : vector(85, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o466", { "bottomCenter" : vector(85, -75, -1) * millimeter, "topCenter" : vector(85, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o467", { "bottomCenter" : vector(85, -65, -1) * millimeter, "topCenter" : vector(85, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o468", { "bottomCenter" : vector(85, -55, -1) * millimeter, "topCenter" : vector(85, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o469", { "bottomCenter" : vector(85, -45, -1) * millimeter, "topCenter" : vector(85, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o470", { "bottomCenter" : vector(85, -35, -1) * millimeter, "topCenter" : vector(85, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o471", { "bottomCenter" : vector(85, -25, -1) * millimeter, "topCenter" : vector(85, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o472", { "bottomCenter" : vector(85, -15, -1) * millimeter, "topCenter" : vector(85, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o473", { "bottomCenter" : vector(85, -5, -1) * millimeter, "topCenter" : vector(85, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o474", { "bottomCenter" : vector(85, 5, -1) * millimeter, "topCenter" : vector(85, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o475", { "bottomCenter" : vector(85, 15, -1) * millimeter, "topCenter" : vector(85, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o476", { "bottomCenter" : vector(85, 25, -1) * millimeter, "topCenter" : vector(85, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o477", { "bottomCenter" : vector(85, 35, -1) * millimeter, "topCenter" : vector(85, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o478", { "bottomCenter" : vector(85, 45, -1) * millimeter, "topCenter" : vector(85, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o479", { "bottomCenter" : vector(95, -145, -1) * millimeter, "topCenter" : vector(95, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o480", { "bottomCenter" : vector(95, -135, -1) * millimeter, "topCenter" : vector(95, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o481", { "bottomCenter" : vector(95, -125, -1) * millimeter, "topCenter" : vector(95, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o482", { "bottomCenter" : vector(95, -115, -1) * millimeter, "topCenter" : vector(95, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o483", { "bottomCenter" : vector(95, -105, -1) * millimeter, "topCenter" : vector(95, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o484", { "bottomCenter" : vector(95, -95, -1) * millimeter, "topCenter" : vector(95, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o485", { "bottomCenter" : vector(95, -85, -1) * millimeter, "topCenter" : vector(95, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o486", { "bottomCenter" : vector(95, -75, -1) * millimeter, "topCenter" : vector(95, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o487", { "bottomCenter" : vector(95, -65, -1) * millimeter, "topCenter" : vector(95, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o488", { "bottomCenter" : vector(95, -55, -1) * millimeter, "topCenter" : vector(95, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o489", { "bottomCenter" : vector(95, -45, -1) * millimeter, "topCenter" : vector(95, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o490", { "bottomCenter" : vector(95, -35, -1) * millimeter, "topCenter" : vector(95, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o491", { "bottomCenter" : vector(95, -25, -1) * millimeter, "topCenter" : vector(95, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o492", { "bottomCenter" : vector(95, -15, -1) * millimeter, "topCenter" : vector(95, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o493", { "bottomCenter" : vector(95, -5, -1) * millimeter, "topCenter" : vector(95, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o494", { "bottomCenter" : vector(95, 5, -1) * millimeter, "topCenter" : vector(95, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o495", { "bottomCenter" : vector(95, 15, -1) * millimeter, "topCenter" : vector(95, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o496", { "bottomCenter" : vector(95, 25, -1) * millimeter, "topCenter" : vector(95, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o497", { "bottomCenter" : vector(95, 35, -1) * millimeter, "topCenter" : vector(95, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o498", { "bottomCenter" : vector(95, 45, -1) * millimeter, "topCenter" : vector(95, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o499", { "bottomCenter" : vector(105, -145, -1) * millimeter, "topCenter" : vector(105, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o500", { "bottomCenter" : vector(105, -135, -1) * millimeter, "topCenter" : vector(105, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o501", { "bottomCenter" : vector(105, -125, -1) * millimeter, "topCenter" : vector(105, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o502", { "bottomCenter" : vector(105, -115, -1) * millimeter, "topCenter" : vector(105, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o503", { "bottomCenter" : vector(105, -105, -1) * millimeter, "topCenter" : vector(105, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o504", { "bottomCenter" : vector(105, -95, -1) * millimeter, "topCenter" : vector(105, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o505", { "bottomCenter" : vector(105, -85, -1) * millimeter, "topCenter" : vector(105, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o506", { "bottomCenter" : vector(105, -75, -1) * millimeter, "topCenter" : vector(105, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o507", { "bottomCenter" : vector(105, -65, -1) * millimeter, "topCenter" : vector(105, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o508", { "bottomCenter" : vector(105, -55, -1) * millimeter, "topCenter" : vector(105, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o509", { "bottomCenter" : vector(105, -45, -1) * millimeter, "topCenter" : vector(105, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o510", { "bottomCenter" : vector(105, -35, -1) * millimeter, "topCenter" : vector(105, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o511", { "bottomCenter" : vector(105, -25, -1) * millimeter, "topCenter" : vector(105, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o512", { "bottomCenter" : vector(105, -15, -1) * millimeter, "topCenter" : vector(105, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o513", { "bottomCenter" : vector(105, -5, -1) * millimeter, "topCenter" : vector(105, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o514", { "bottomCenter" : vector(105, 5, -1) * millimeter, "topCenter" : vector(105, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o515", { "bottomCenter" : vector(105, 15, -1) * millimeter, "topCenter" : vector(105, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o516", { "bottomCenter" : vector(105, 25, -1) * millimeter, "topCenter" : vector(105, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o517", { "bottomCenter" : vector(105, 35, -1) * millimeter, "topCenter" : vector(105, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o518", { "bottomCenter" : vector(105, 45, -1) * millimeter, "topCenter" : vector(105, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o519", { "bottomCenter" : vector(115, -145, -1) * millimeter, "topCenter" : vector(115, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o520", { "bottomCenter" : vector(115, -135, -1) * millimeter, "topCenter" : vector(115, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o521", { "bottomCenter" : vector(115, -125, -1) * millimeter, "topCenter" : vector(115, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o522", { "bottomCenter" : vector(115, -115, -1) * millimeter, "topCenter" : vector(115, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o523", { "bottomCenter" : vector(115, -105, -1) * millimeter, "topCenter" : vector(115, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o524", { "bottomCenter" : vector(115, -95, -1) * millimeter, "topCenter" : vector(115, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o525", { "bottomCenter" : vector(115, -85, -1) * millimeter, "topCenter" : vector(115, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o526", { "bottomCenter" : vector(115, -75, -1) * millimeter, "topCenter" : vector(115, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o527", { "bottomCenter" : vector(115, -65, -1) * millimeter, "topCenter" : vector(115, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o528", { "bottomCenter" : vector(115, -55, -1) * millimeter, "topCenter" : vector(115, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o529", { "bottomCenter" : vector(115, -45, -1) * millimeter, "topCenter" : vector(115, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o530", { "bottomCenter" : vector(115, -35, -1) * millimeter, "topCenter" : vector(115, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o531", { "bottomCenter" : vector(115, -25, -1) * millimeter, "topCenter" : vector(115, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o532", { "bottomCenter" : vector(115, -15, -1) * millimeter, "topCenter" : vector(115, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o533", { "bottomCenter" : vector(115, -5, -1) * millimeter, "topCenter" : vector(115, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o534", { "bottomCenter" : vector(115, 5, -1) * millimeter, "topCenter" : vector(115, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o535", { "bottomCenter" : vector(115, 15, -1) * millimeter, "topCenter" : vector(115, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o536", { "bottomCenter" : vector(115, 25, -1) * millimeter, "topCenter" : vector(115, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o537", { "bottomCenter" : vector(115, 35, -1) * millimeter, "topCenter" : vector(115, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o538", { "bottomCenter" : vector(115, 45, -1) * millimeter, "topCenter" : vector(115, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o539", { "bottomCenter" : vector(125, -145, -1) * millimeter, "topCenter" : vector(125, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o540", { "bottomCenter" : vector(125, -135, -1) * millimeter, "topCenter" : vector(125, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o541", { "bottomCenter" : vector(125, -125, -1) * millimeter, "topCenter" : vector(125, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o542", { "bottomCenter" : vector(125, -115, -1) * millimeter, "topCenter" : vector(125, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o543", { "bottomCenter" : vector(125, -105, -1) * millimeter, "topCenter" : vector(125, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o544", { "bottomCenter" : vector(125, -95, -1) * millimeter, "topCenter" : vector(125, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o545", { "bottomCenter" : vector(125, -85, -1) * millimeter, "topCenter" : vector(125, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o546", { "bottomCenter" : vector(125, -75, -1) * millimeter, "topCenter" : vector(125, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o547", { "bottomCenter" : vector(125, -65, -1) * millimeter, "topCenter" : vector(125, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o548", { "bottomCenter" : vector(125, -55, -1) * millimeter, "topCenter" : vector(125, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o549", { "bottomCenter" : vector(125, -45, -1) * millimeter, "topCenter" : vector(125, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o550", { "bottomCenter" : vector(125, -35, -1) * millimeter, "topCenter" : vector(125, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o551", { "bottomCenter" : vector(125, -25, -1) * millimeter, "topCenter" : vector(125, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o552", { "bottomCenter" : vector(125, -15, -1) * millimeter, "topCenter" : vector(125, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o553", { "bottomCenter" : vector(125, -5, -1) * millimeter, "topCenter" : vector(125, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o554", { "bottomCenter" : vector(125, 5, -1) * millimeter, "topCenter" : vector(125, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o555", { "bottomCenter" : vector(125, 15, -1) * millimeter, "topCenter" : vector(125, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o556", { "bottomCenter" : vector(125, 25, -1) * millimeter, "topCenter" : vector(125, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o557", { "bottomCenter" : vector(125, 35, -1) * millimeter, "topCenter" : vector(125, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o558", { "bottomCenter" : vector(125, 45, -1) * millimeter, "topCenter" : vector(125, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o559", { "bottomCenter" : vector(135, -145, -1) * millimeter, "topCenter" : vector(135, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o560", { "bottomCenter" : vector(135, -135, -1) * millimeter, "topCenter" : vector(135, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o561", { "bottomCenter" : vector(135, -125, -1) * millimeter, "topCenter" : vector(135, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o562", { "bottomCenter" : vector(135, -115, -1) * millimeter, "topCenter" : vector(135, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o563", { "bottomCenter" : vector(135, -105, -1) * millimeter, "topCenter" : vector(135, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o564", { "bottomCenter" : vector(135, -95, -1) * millimeter, "topCenter" : vector(135, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o565", { "bottomCenter" : vector(135, -85, -1) * millimeter, "topCenter" : vector(135, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o566", { "bottomCenter" : vector(135, -75, -1) * millimeter, "topCenter" : vector(135, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o567", { "bottomCenter" : vector(135, -65, -1) * millimeter, "topCenter" : vector(135, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o568", { "bottomCenter" : vector(135, -55, -1) * millimeter, "topCenter" : vector(135, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o569", { "bottomCenter" : vector(135, -45, -1) * millimeter, "topCenter" : vector(135, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o570", { "bottomCenter" : vector(135, -35, -1) * millimeter, "topCenter" : vector(135, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o571", { "bottomCenter" : vector(135, -25, -1) * millimeter, "topCenter" : vector(135, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o572", { "bottomCenter" : vector(135, -15, -1) * millimeter, "topCenter" : vector(135, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o573", { "bottomCenter" : vector(135, -5, -1) * millimeter, "topCenter" : vector(135, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o574", { "bottomCenter" : vector(135, 5, -1) * millimeter, "topCenter" : vector(135, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o575", { "bottomCenter" : vector(135, 15, -1) * millimeter, "topCenter" : vector(135, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o576", { "bottomCenter" : vector(135, 25, -1) * millimeter, "topCenter" : vector(135, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o577", { "bottomCenter" : vector(135, 35, -1) * millimeter, "topCenter" : vector(135, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o578", { "bottomCenter" : vector(135, 45, -1) * millimeter, "topCenter" : vector(135, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o579", { "bottomCenter" : vector(145, -135, -1) * millimeter, "topCenter" : vector(145, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o580", { "bottomCenter" : vector(145, -125, -1) * millimeter, "topCenter" : vector(145, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o581", { "bottomCenter" : vector(145, -115, -1) * millimeter, "topCenter" : vector(145, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o582", { "bottomCenter" : vector(145, -105, -1) * millimeter, "topCenter" : vector(145, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o583", { "bottomCenter" : vector(145, -95, -1) * millimeter, "topCenter" : vector(145, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o584", { "bottomCenter" : vector(145, -85, -1) * millimeter, "topCenter" : vector(145, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o585", { "bottomCenter" : vector(145, -75, -1) * millimeter, "topCenter" : vector(145, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o586", { "bottomCenter" : vector(145, -65, -1) * millimeter, "topCenter" : vector(145, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o587", { "bottomCenter" : vector(145, -55, -1) * millimeter, "topCenter" : vector(145, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o588", { "bottomCenter" : vector(145, -45, -1) * millimeter, "topCenter" : vector(145, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o589", { "bottomCenter" : vector(145, -35, -1) * millimeter, "topCenter" : vector(145, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o590", { "bottomCenter" : vector(145, -25, -1) * millimeter, "topCenter" : vector(145, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o591", { "bottomCenter" : vector(145, -15, -1) * millimeter, "topCenter" : vector(145, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o592", { "bottomCenter" : vector(145, -5, -1) * millimeter, "topCenter" : vector(145, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o593", { "bottomCenter" : vector(145, 5, -1) * millimeter, "topCenter" : vector(145, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o594", { "bottomCenter" : vector(145, 15, -1) * millimeter, "topCenter" : vector(145, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o595", { "bottomCenter" : vector(145, 25, -1) * millimeter, "topCenter" : vector(145, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o596", { "bottomCenter" : vector(145, 35, -1) * millimeter, "topCenter" : vector(145, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    pgOp(context, C5 + "o597", vector(0, 61.8, 0) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-86.5, 60], [-86.558, 60.585], [-86.728, 61.148], [-87.006, 61.667], [-87.379, 62.121], [-87.833, 62.494], [-88.352, 62.772], [-88.915, 62.942], [-89.5, 63], [-113.5, 63], [-114.085, 62.942], [-114.648, 62.772], [-115.167, 62.494], [-115.621, 62.121], [-115.994, 61.667], [-116.272, 61.148], [-116.442, 60.585], [-116.5, 60], [-116.5, 36], [-116.442, 35.415], [-116.272, 34.852], [-115.994, 34.333], [-115.621, 33.879], [-115.167, 33.506], [-114.648, 33.228], [-114.085, 33.058], [-113.5, 33], [-89.5, 33], [-88.915, 33.058], [-88.352, 33.228], [-87.833, 33.506], [-87.379, 33.879], [-87.006, 34.333], [-86.728, 34.852], [-86.558, 35.415], [-86.5, 36]], 6.8);
    fCylinder(context, C5 + "o598", { "bottomCenter" : vector(-121.5, 55, 28) * millimeter, "topCenter" : vector(-121.5, 59.4, 28) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o599", { "bottomCenter" : vector(-121.5, 55, 68) * millimeter, "topCenter" : vector(-121.5, 59.4, 68) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o600", { "bottomCenter" : vector(-81.5, 55, 28) * millimeter, "topCenter" : vector(-81.5, 59.4, 28) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o601", { "bottomCenter" : vector(-81.5, 55, 68) * millimeter, "topCenter" : vector(-81.5, 59.4, 68) * millimeter, "radius" : 1.7 * millimeter });
    pgOp(context, C5 + "o602", vector(0, 61.8, 0) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[15, 87], [14.942, 87.585], [14.772, 88.148], [14.494, 88.667], [14.121, 89.121], [13.667, 89.494], [13.148, 89.772], [12.585, 89.942], [12, 90], [-12, 90], [-12.585, 89.942], [-13.148, 89.772], [-13.667, 89.494], [-14.121, 89.121], [-14.494, 88.667], [-14.772, 88.148], [-14.942, 87.585], [-15, 87], [-15, 63], [-14.942, 62.415], [-14.772, 61.852], [-14.494, 61.333], [-14.121, 60.879], [-13.667, 60.506], [-13.148, 60.228], [-12.585, 60.058], [-12, 60], [12, 60], [12.585, 60.058], [13.148, 60.228], [13.667, 60.506], [14.121, 60.879], [14.494, 61.333], [14.772, 61.852], [14.942, 62.415], [15, 63]], 15.8);
    fCylinder(context, C5 + "o603", { "bottomCenter" : vector(-20, 46, 55) * millimeter, "topCenter" : vector(-20, 59.4, 55) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o604", { "bottomCenter" : vector(-20, 46, 95) * millimeter, "topCenter" : vector(-20, 59.4, 95) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o605", { "bottomCenter" : vector(20, 46, 55) * millimeter, "topCenter" : vector(20, 59.4, 55) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o606", { "bottomCenter" : vector(20, 46, 95) * millimeter, "topCenter" : vector(20, 59.4, 95) * millimeter, "radius" : 1.7 * millimeter });
    pgOp(context, C5 + "o607", vector(0, -147.8, 0) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-103, 42], [-103.058, 42.585], [-103.228, 43.148], [-103.506, 43.667], [-103.879, 44.121], [-104.333, 44.494], [-104.852, 44.772], [-105.415, 44.942], [-106, 45], [-130, 45], [-130.585, 44.942], [-131.148, 44.772], [-131.667, 44.494], [-132.121, 44.121], [-132.494, 43.667], [-132.772, 43.148], [-132.942, 42.585], [-133, 42], [-133, 18], [-132.942, 17.415], [-132.772, 16.852], [-132.494, 16.333], [-132.121, 15.879], [-131.667, 15.506], [-131.148, 15.228], [-130.585, 15.058], [-130, 15], [-106, 15], [-105.415, 15.058], [-104.852, 15.228], [-104.333, 15.506], [-103.879, 15.879], [-103.506, 16.333], [-103.228, 16.852], [-103.058, 17.415], [-103, 18]], 6.8);
    fCylinder(context, C5 + "o608", { "bottomCenter" : vector(-138, -154.6, 10) * millimeter, "topCenter" : vector(-138, -150.2, 10) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o609", { "bottomCenter" : vector(-138, -154.6, 50) * millimeter, "topCenter" : vector(-138, -150.2, 50) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o610", { "bottomCenter" : vector(-98, -154.6, 10) * millimeter, "topCenter" : vector(-98, -150.2, 10) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o611", { "bottomCenter" : vector(-98, -154.6, 50) * millimeter, "topCenter" : vector(-98, -150.2, 50) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o612", { "bottomCenter" : vector(-101.5, 55, 14) * millimeter, "topCenter" : vector(-101.5, 59.4, 14) * millimeter, "radius" : 4.1 * millimeter });
    fCylinder(context, C5 + "o613", { "bottomCenter" : vector(-49.75, -154.6, 32.5) * millimeter, "topCenter" : vector(-49.75, -150.2, 32.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o614", { "bottomCenter" : vector(-19.75, -154.6, 12.5) * millimeter, "topCenter" : vector(-19.75, -150.2, 12.5) * millimeter, "radius" : 1.7 * millimeter });
    fCuboid(context, C5 + "o615", { "corner1" : vector(0, -163.6, -10) * millimeter, "corner2" : vector(171, 68.4, 138.6) * millimeter });
    prog[] = "Abziehen Stufe 5";
    cutAll(context, id + "p2WanneL_x5", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]), qCreatedBy(C5, EntityType.BODY));
    prog[] = "Körper Stufe 6";
    const A6 = id + "p2WanneL_a6";
    fCuboid(context, A6 + "s0", { "corner1" : vector(-3, -151.2, 1.9) * millimeter, "corner2" : vector(9, 56, 4.8) * millimeter });
    fCuboid(context, A6 + "s1", { "corner1" : vector(-0.01, -151.7, 2.4) * millimeter, "corner2" : vector(9, -148.8, 100) * millimeter });
    fCuboid(context, A6 + "s2", { "corner1" : vector(-3, 53.6, 2.4) * millimeter, "corner2" : vector(9, 56.5, 52) * millimeter });
    prog[] = "Vereinigen Stufe 6";
    unionAll(context, id + "p2WanneL_u6", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A6, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 7";
    const C7 = id + "p2WanneL_c7";
    fCylinder(context, C7 + "o0", { "bottomCenter" : vector(4.5, -140, -1) * millimeter, "topCenter" : vector(4.5, -140, 5.8) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C7 + "o1", { "bottomCenter" : vector(4.5, -100, -1) * millimeter, "topCenter" : vector(4.5, -100, 5.8) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C7 + "o2", { "bottomCenter" : vector(4.5, -60, -1) * millimeter, "topCenter" : vector(4.5, -60, 5.8) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C7 + "o3", { "bottomCenter" : vector(4.5, -20, -1) * millimeter, "topCenter" : vector(4.5, -20, 5.8) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C7 + "o4", { "bottomCenter" : vector(4.5, 20, -1) * millimeter, "topCenter" : vector(4.5, 20, 5.8) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C7 + "o5", { "bottomCenter" : vector(4.5, -154.6, 20) * millimeter, "topCenter" : vector(4.5, -147.8, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C7 + "o6", { "bottomCenter" : vector(4.5, -154.6, 60) * millimeter, "topCenter" : vector(4.5, -147.8, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C7 + "o7", { "bottomCenter" : vector(4.5, -154.6, 95) * millimeter, "topCenter" : vector(4.5, -147.8, 95) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C7 + "o8", { "bottomCenter" : vector(4.5, 52.6, 20) * millimeter, "topCenter" : vector(4.5, 59.4, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C7 + "o9", { "bottomCenter" : vector(4.5, 52.6, 45) * millimeter, "topCenter" : vector(4.5, 59.4, 45) * millimeter, "radius" : 1.7 * millimeter });
    pgOp(context, C7 + "o10", vector(0, 61.8, 0) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[15, 87], [14.942, 87.585], [14.772, 88.148], [14.494, 88.667], [14.121, 89.121], [13.667, 89.494], [13.148, 89.772], [12.585, 89.942], [12, 90], [-12, 90], [-12.585, 89.942], [-13.148, 89.772], [-13.667, 89.494], [-14.121, 89.121], [-14.494, 88.667], [-14.772, 88.148], [-14.942, 87.585], [-15, 87], [-15, 63], [-14.942, 62.415], [-14.772, 61.852], [-14.494, 61.333], [-14.121, 60.879], [-13.667, 60.506], [-13.148, 60.228], [-12.585, 60.058], [-12, 60], [12, 60], [12.585, 60.058], [13.148, 60.228], [13.667, 60.506], [14.121, 60.879], [14.494, 61.333], [14.772, 61.852], [14.942, 62.415], [15, 63]], 9.2);
    fCylinder(context, C7 + "o11", { "bottomCenter" : vector(-20, 52.6, 55) * millimeter, "topCenter" : vector(-20, 59.4, 55) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C7 + "o12", { "bottomCenter" : vector(-20, 52.6, 95) * millimeter, "topCenter" : vector(-20, 59.4, 95) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C7 + "o13", { "bottomCenter" : vector(20, 52.6, 55) * millimeter, "topCenter" : vector(20, 59.4, 55) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C7 + "o14", { "bottomCenter" : vector(20, 52.6, 95) * millimeter, "topCenter" : vector(20, 59.4, 95) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 7";
    cutAll(context, id + "p2WanneL_x7", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A6, EntityType.BODY)]), qCreatedBy(C7, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A6, EntityType.BODY)]), "Wanne links (Druck 1 von 2, Lasche über die Naht)", color(0.87, 0.81, 0.69));
}

function p2_p2WanneR(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2WanneR_a0";
    pgOp(context, A0 + "s0", vector(0, 0, 0) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[151, 50.4], [150.846, 51.961], [150.391, 53.461], [149.652, 54.845], [148.657, 56.057], [147.445, 57.052], [146.061, 57.791], [144.561, 58.246], [143, 58.4], [-143, 58.4], [-144.561, 58.246], [-146.061, 57.791], [-147.445, 57.052], [-148.657, 56.057], [-149.652, 54.845], [-150.391, 53.461], [-150.846, 51.961], [-151, 50.4], [-151, -145.6], [-150.846, -147.161], [-150.391, -148.661], [-149.652, -150.045], [-148.657, -151.257], [-147.445, -152.252], [-146.061, -152.991], [-144.561, -153.446], [-143, -153.6], [143, -153.6], [144.561, -153.446], [146.061, -152.991], [147.445, -152.252], [148.657, -151.257], [149.652, -150.045], [150.391, -148.661], [150.846, -147.161], [151, -145.6]], 128.6);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2WanneR_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2WanneR_c1";
    pgOp(context, C1 + "o0", vector(0, 0, 2.4) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[148.6, 50.4], [148.492, 51.493], [148.174, 52.543], [147.656, 53.511], [146.96, 54.36], [146.111, 55.056], [145.143, 55.574], [144.093, 55.892], [143, 56], [-143, 56], [-144.093, 55.892], [-145.143, 55.574], [-146.111, 55.056], [-146.96, 54.36], [-147.656, 53.511], [-148.174, 52.543], [-148.492, 51.493], [-148.6, 50.4], [-148.6, -145.6], [-148.492, -146.693], [-148.174, -147.743], [-147.656, -148.711], [-146.96, -149.56], [-146.111, -150.256], [-145.143, -150.774], [-144.093, -151.092], [-143, -151.2], [143, -151.2], [144.093, -151.092], [145.143, -150.774], [146.111, -150.256], [146.96, -149.56], [147.656, -148.711], [148.174, -147.743], [148.492, -146.693], [148.6, -145.6]], 127.2);
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2WanneR_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "p2WanneR_a2";
    fCylinder(context, A2 + "s0", { "bottomCenter" : vector(-144.6, -147.2, 1.9) * millimeter, "topCenter" : vector(-144.6, -147.2, 128.6) * millimeter, "radius" : 6.5 * millimeter });
    fCylinder(context, A2 + "s1", { "bottomCenter" : vector(-144.6, 52, 1.9) * millimeter, "topCenter" : vector(-144.6, 52, 128.6) * millimeter, "radius" : 6.5 * millimeter });
    fCylinder(context, A2 + "s2", { "bottomCenter" : vector(144.6, -147.2, 1.9) * millimeter, "topCenter" : vector(144.6, -147.2, 128.6) * millimeter, "radius" : 6.5 * millimeter });
    fCylinder(context, A2 + "s3", { "bottomCenter" : vector(144.6, 52, 1.9) * millimeter, "topCenter" : vector(144.6, 52, 128.6) * millimeter, "radius" : 6.5 * millimeter });
    fCylinder(context, A2 + "s4", { "bottomCenter" : vector(149.1, -46.5, 20.5) * millimeter, "topCenter" : vector(143.6, -46.5, 20.5) * millimeter, "radius" : 3 * millimeter });
    fCylinder(context, A2 + "s5", { "bottomCenter" : vector(149.1, -46.5, 69.5) * millimeter, "topCenter" : vector(143.6, -46.5, 69.5) * millimeter, "radius" : 3 * millimeter });
    fCylinder(context, A2 + "s6", { "bottomCenter" : vector(149.1, 11.5, 20.5) * millimeter, "topCenter" : vector(143.6, 11.5, 20.5) * millimeter, "radius" : 3 * millimeter });
    fCylinder(context, A2 + "s7", { "bottomCenter" : vector(149.1, 11.5, 69.5) * millimeter, "topCenter" : vector(143.6, 11.5, 69.5) * millimeter, "radius" : 3 * millimeter });
    fCylinder(context, A2 + "s8", { "bottomCenter" : vector(-149.1, -44, 17.5) * millimeter, "topCenter" : vector(-143.6, -44, 17.5) * millimeter, "radius" : 3 * millimeter });
    fCylinder(context, A2 + "s9", { "bottomCenter" : vector(-149.1, -44, 66.5) * millimeter, "topCenter" : vector(-143.6, -44, 66.5) * millimeter, "radius" : 3 * millimeter });
    fCylinder(context, A2 + "s10", { "bottomCenter" : vector(-149.1, 14, 17.5) * millimeter, "topCenter" : vector(-143.6, 14, 17.5) * millimeter, "radius" : 3 * millimeter });
    fCylinder(context, A2 + "s11", { "bottomCenter" : vector(-149.1, 14, 66.5) * millimeter, "topCenter" : vector(-143.6, 14, 66.5) * millimeter, "radius" : 3 * millimeter });
    fCuboid(context, A2 + "s12", { "corner1" : vector(124.6, -142.5, 1.9) * millimeter, "corner2" : vector(149.1, -138.5, 20) * millimeter });
    fCuboid(context, A2 + "s13", { "corner1" : vector(124.6, -102.5, 1.9) * millimeter, "corner2" : vector(149.1, -98.5, 20) * millimeter });
    fCuboid(context, A2 + "s14", { "corner1" : vector(124.6, -142.5, 19.99) * millimeter, "corner2" : vector(149.1, -140, 45) * millimeter });
    fCuboid(context, A2 + "s15", { "corner1" : vector(124.6, -101, 19.99) * millimeter, "corner2" : vector(149.1, -98.5, 45) * millimeter });
    fCuboid(context, A2 + "s16", { "corner1" : vector(38.8, -150.2, 1.9) * millimeter, "corner2" : vector(55.2, -143.2, 5.4) * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "p2WanneR_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 3";
    const C3 = id + "p2WanneR_c3";
    fCuboid(context, C3 + "o0", { "corner1" : vector(40, -151.2, 2.4) * millimeter, "corner2" : vector(54, -144.4, 6.4) * millimeter });
    prog[] = "Abziehen Stufe 3";
    cutAll(context, id + "p2WanneR_x3", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), qCreatedBy(C3, EntityType.BODY));
    prog[] = "Körper Stufe 4";
    const A4 = id + "p2WanneR_a4";
    fCuboid(context, A4 + "s0", { "corner1" : vector(56.8, -150.2, 1.9) * millimeter, "corner2" : vector(73.2, -143.2, 5.4) * millimeter });
    prog[] = "Vereinigen Stufe 4";
    unionAll(context, id + "p2WanneR_u4", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 5";
    const C5 = id + "p2WanneR_c5";
    fCuboid(context, C5 + "o0", { "corner1" : vector(58, -151.2, 2.4) * millimeter, "corner2" : vector(72, -144.4, 6.4) * millimeter });
    fCuboid(context, C5 + "o1", { "corner1" : vector(151, -158.6, -1) * millimeter, "corner2" : vector(156, 63.4, 129.6) * millimeter });
    fCuboid(context, C5 + "o2", { "corner1" : vector(-156, -158.6, -1) * millimeter, "corner2" : vector(-151, 63.4, 129.6) * millimeter });
    fCuboid(context, C5 + "o3", { "corner1" : vector(-156, 58.4, -1) * millimeter, "corner2" : vector(156, 63.4, 129.6) * millimeter });
    fCuboid(context, C5 + "o4", { "corner1" : vector(-156, -158.6, -1) * millimeter, "corner2" : vector(156, -153.6, 129.6) * millimeter });
    pgOp(context, C5 + "o5", vector(0, 0, -1) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[-151, -153.6], [-151, -145.6], [-150.846, -147.161], [-150.391, -148.661], [-149.652, -150.045], [-148.657, -151.257], [-147.445, -152.252], [-146.061, -152.991], [-144.561, -153.446], [-143, -153.6]], 130.6);
    pgOp(context, C5 + "o6", vector(0, 0, -1) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[-151, 58.4], [-151, 50.4], [-150.846, 51.961], [-150.391, 53.461], [-149.652, 54.845], [-148.657, 56.057], [-147.445, 57.052], [-146.061, 57.791], [-144.561, 58.246], [-143, 58.4]], 130.6);
    pgOp(context, C5 + "o7", vector(0, 0, -1) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[151, -153.6], [151, -145.6], [150.846, -147.161], [150.391, -148.661], [149.652, -150.045], [148.657, -151.257], [147.445, -152.252], [146.061, -152.991], [144.561, -153.446], [143, -153.6]], 130.6);
    pgOp(context, C5 + "o8", vector(0, 0, -1) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[151, 58.4], [151, 50.4], [150.846, 51.961], [150.391, 53.461], [149.652, 54.845], [148.657, 56.057], [147.445, 57.052], [146.061, 57.791], [144.561, 58.246], [143, 58.4]], 130.6);
    fCylinder(context, C5 + "o9", { "bottomCenter" : vector(-144.6, -147.2, 112.6) * millimeter, "topCenter" : vector(-144.6, -147.2, 129.6) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C5 + "o10", { "bottomCenter" : vector(-144.6, 52, 112.6) * millimeter, "topCenter" : vector(-144.6, 52, 129.6) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C5 + "o11", { "bottomCenter" : vector(144.6, -147.2, 112.6) * millimeter, "topCenter" : vector(144.6, -147.2, 129.6) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C5 + "o12", { "bottomCenter" : vector(144.6, 52, 112.6) * millimeter, "topCenter" : vector(144.6, 52, 129.6) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C5 + "o13", { "bottomCenter" : vector(142.6, -46.5, 20.5) * millimeter, "topCenter" : vector(147.6, -46.5, 20.5) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C5 + "o14", { "bottomCenter" : vector(142.6, -46.5, 69.5) * millimeter, "topCenter" : vector(147.6, -46.5, 69.5) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C5 + "o15", { "bottomCenter" : vector(142.6, 11.5, 20.5) * millimeter, "topCenter" : vector(147.6, 11.5, 20.5) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C5 + "o16", { "bottomCenter" : vector(142.6, 11.5, 69.5) * millimeter, "topCenter" : vector(147.6, 11.5, 69.5) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C5 + "o17", { "bottomCenter" : vector(-142.6, -44, 17.5) * millimeter, "topCenter" : vector(-147.6, -44, 17.5) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C5 + "o18", { "bottomCenter" : vector(-142.6, -44, 66.5) * millimeter, "topCenter" : vector(-147.6, -44, 66.5) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C5 + "o19", { "bottomCenter" : vector(-142.6, 14, 17.5) * millimeter, "topCenter" : vector(-147.6, 14, 17.5) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C5 + "o20", { "bottomCenter" : vector(-142.6, 14, 66.5) * millimeter, "topCenter" : vector(-147.6, 14, 66.5) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C5 + "o21", { "bottomCenter" : vector(-145, -135, -1) * millimeter, "topCenter" : vector(-145, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o22", { "bottomCenter" : vector(-145, -125, -1) * millimeter, "topCenter" : vector(-145, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o23", { "bottomCenter" : vector(-145, -115, -1) * millimeter, "topCenter" : vector(-145, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o24", { "bottomCenter" : vector(-145, -105, -1) * millimeter, "topCenter" : vector(-145, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o25", { "bottomCenter" : vector(-145, -95, -1) * millimeter, "topCenter" : vector(-145, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o26", { "bottomCenter" : vector(-145, -85, -1) * millimeter, "topCenter" : vector(-145, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o27", { "bottomCenter" : vector(-145, -75, -1) * millimeter, "topCenter" : vector(-145, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o28", { "bottomCenter" : vector(-145, -65, -1) * millimeter, "topCenter" : vector(-145, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o29", { "bottomCenter" : vector(-145, -55, -1) * millimeter, "topCenter" : vector(-145, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o30", { "bottomCenter" : vector(-145, -45, -1) * millimeter, "topCenter" : vector(-145, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o31", { "bottomCenter" : vector(-145, -35, -1) * millimeter, "topCenter" : vector(-145, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o32", { "bottomCenter" : vector(-145, -25, -1) * millimeter, "topCenter" : vector(-145, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o33", { "bottomCenter" : vector(-145, -15, -1) * millimeter, "topCenter" : vector(-145, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o34", { "bottomCenter" : vector(-145, -5, -1) * millimeter, "topCenter" : vector(-145, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o35", { "bottomCenter" : vector(-145, 5, -1) * millimeter, "topCenter" : vector(-145, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o36", { "bottomCenter" : vector(-145, 15, -1) * millimeter, "topCenter" : vector(-145, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o37", { "bottomCenter" : vector(-145, 25, -1) * millimeter, "topCenter" : vector(-145, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o38", { "bottomCenter" : vector(-145, 35, -1) * millimeter, "topCenter" : vector(-145, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o39", { "bottomCenter" : vector(-135, -145, -1) * millimeter, "topCenter" : vector(-135, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o40", { "bottomCenter" : vector(-135, -135, -1) * millimeter, "topCenter" : vector(-135, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o41", { "bottomCenter" : vector(-135, -125, -1) * millimeter, "topCenter" : vector(-135, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o42", { "bottomCenter" : vector(-135, -115, -1) * millimeter, "topCenter" : vector(-135, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o43", { "bottomCenter" : vector(-135, -105, -1) * millimeter, "topCenter" : vector(-135, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o44", { "bottomCenter" : vector(-135, -95, -1) * millimeter, "topCenter" : vector(-135, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o45", { "bottomCenter" : vector(-135, -85, -1) * millimeter, "topCenter" : vector(-135, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o46", { "bottomCenter" : vector(-135, -75, -1) * millimeter, "topCenter" : vector(-135, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o47", { "bottomCenter" : vector(-135, -65, -1) * millimeter, "topCenter" : vector(-135, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o48", { "bottomCenter" : vector(-135, -55, -1) * millimeter, "topCenter" : vector(-135, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o49", { "bottomCenter" : vector(-135, -45, -1) * millimeter, "topCenter" : vector(-135, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o50", { "bottomCenter" : vector(-135, -35, -1) * millimeter, "topCenter" : vector(-135, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o51", { "bottomCenter" : vector(-135, -25, -1) * millimeter, "topCenter" : vector(-135, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o52", { "bottomCenter" : vector(-135, -15, -1) * millimeter, "topCenter" : vector(-135, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o53", { "bottomCenter" : vector(-135, -5, -1) * millimeter, "topCenter" : vector(-135, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o54", { "bottomCenter" : vector(-135, 5, -1) * millimeter, "topCenter" : vector(-135, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o55", { "bottomCenter" : vector(-135, 15, -1) * millimeter, "topCenter" : vector(-135, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o56", { "bottomCenter" : vector(-135, 25, -1) * millimeter, "topCenter" : vector(-135, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o57", { "bottomCenter" : vector(-135, 35, -1) * millimeter, "topCenter" : vector(-135, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o58", { "bottomCenter" : vector(-135, 45, -1) * millimeter, "topCenter" : vector(-135, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o59", { "bottomCenter" : vector(-125, -145, -1) * millimeter, "topCenter" : vector(-125, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o60", { "bottomCenter" : vector(-125, -135, -1) * millimeter, "topCenter" : vector(-125, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o61", { "bottomCenter" : vector(-125, -125, -1) * millimeter, "topCenter" : vector(-125, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o62", { "bottomCenter" : vector(-125, -115, -1) * millimeter, "topCenter" : vector(-125, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o63", { "bottomCenter" : vector(-125, -105, -1) * millimeter, "topCenter" : vector(-125, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o64", { "bottomCenter" : vector(-125, -95, -1) * millimeter, "topCenter" : vector(-125, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o65", { "bottomCenter" : vector(-125, -85, -1) * millimeter, "topCenter" : vector(-125, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o66", { "bottomCenter" : vector(-125, -75, -1) * millimeter, "topCenter" : vector(-125, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o67", { "bottomCenter" : vector(-125, -65, -1) * millimeter, "topCenter" : vector(-125, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o68", { "bottomCenter" : vector(-125, -55, -1) * millimeter, "topCenter" : vector(-125, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o69", { "bottomCenter" : vector(-125, -45, -1) * millimeter, "topCenter" : vector(-125, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o70", { "bottomCenter" : vector(-125, -35, -1) * millimeter, "topCenter" : vector(-125, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o71", { "bottomCenter" : vector(-125, -25, -1) * millimeter, "topCenter" : vector(-125, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o72", { "bottomCenter" : vector(-125, -15, -1) * millimeter, "topCenter" : vector(-125, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o73", { "bottomCenter" : vector(-125, -5, -1) * millimeter, "topCenter" : vector(-125, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o74", { "bottomCenter" : vector(-125, 5, -1) * millimeter, "topCenter" : vector(-125, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o75", { "bottomCenter" : vector(-125, 15, -1) * millimeter, "topCenter" : vector(-125, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o76", { "bottomCenter" : vector(-125, 25, -1) * millimeter, "topCenter" : vector(-125, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o77", { "bottomCenter" : vector(-125, 35, -1) * millimeter, "topCenter" : vector(-125, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o78", { "bottomCenter" : vector(-125, 45, -1) * millimeter, "topCenter" : vector(-125, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o79", { "bottomCenter" : vector(-115, -145, -1) * millimeter, "topCenter" : vector(-115, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o80", { "bottomCenter" : vector(-115, -135, -1) * millimeter, "topCenter" : vector(-115, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o81", { "bottomCenter" : vector(-115, -125, -1) * millimeter, "topCenter" : vector(-115, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o82", { "bottomCenter" : vector(-115, -115, -1) * millimeter, "topCenter" : vector(-115, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o83", { "bottomCenter" : vector(-115, -105, -1) * millimeter, "topCenter" : vector(-115, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o84", { "bottomCenter" : vector(-115, -95, -1) * millimeter, "topCenter" : vector(-115, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o85", { "bottomCenter" : vector(-115, -85, -1) * millimeter, "topCenter" : vector(-115, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o86", { "bottomCenter" : vector(-115, -75, -1) * millimeter, "topCenter" : vector(-115, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o87", { "bottomCenter" : vector(-115, -65, -1) * millimeter, "topCenter" : vector(-115, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o88", { "bottomCenter" : vector(-115, -55, -1) * millimeter, "topCenter" : vector(-115, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o89", { "bottomCenter" : vector(-115, -45, -1) * millimeter, "topCenter" : vector(-115, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o90", { "bottomCenter" : vector(-115, -35, -1) * millimeter, "topCenter" : vector(-115, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o91", { "bottomCenter" : vector(-115, -25, -1) * millimeter, "topCenter" : vector(-115, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o92", { "bottomCenter" : vector(-115, -15, -1) * millimeter, "topCenter" : vector(-115, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o93", { "bottomCenter" : vector(-115, -5, -1) * millimeter, "topCenter" : vector(-115, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o94", { "bottomCenter" : vector(-115, 5, -1) * millimeter, "topCenter" : vector(-115, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o95", { "bottomCenter" : vector(-115, 15, -1) * millimeter, "topCenter" : vector(-115, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o96", { "bottomCenter" : vector(-115, 25, -1) * millimeter, "topCenter" : vector(-115, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o97", { "bottomCenter" : vector(-115, 35, -1) * millimeter, "topCenter" : vector(-115, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o98", { "bottomCenter" : vector(-115, 45, -1) * millimeter, "topCenter" : vector(-115, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o99", { "bottomCenter" : vector(-105, -145, -1) * millimeter, "topCenter" : vector(-105, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o100", { "bottomCenter" : vector(-105, -135, -1) * millimeter, "topCenter" : vector(-105, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o101", { "bottomCenter" : vector(-105, -125, -1) * millimeter, "topCenter" : vector(-105, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o102", { "bottomCenter" : vector(-105, -115, -1) * millimeter, "topCenter" : vector(-105, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o103", { "bottomCenter" : vector(-105, -105, -1) * millimeter, "topCenter" : vector(-105, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o104", { "bottomCenter" : vector(-105, -95, -1) * millimeter, "topCenter" : vector(-105, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o105", { "bottomCenter" : vector(-105, -85, -1) * millimeter, "topCenter" : vector(-105, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o106", { "bottomCenter" : vector(-105, -75, -1) * millimeter, "topCenter" : vector(-105, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o107", { "bottomCenter" : vector(-105, -65, -1) * millimeter, "topCenter" : vector(-105, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o108", { "bottomCenter" : vector(-105, -55, -1) * millimeter, "topCenter" : vector(-105, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o109", { "bottomCenter" : vector(-105, -45, -1) * millimeter, "topCenter" : vector(-105, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o110", { "bottomCenter" : vector(-105, -35, -1) * millimeter, "topCenter" : vector(-105, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o111", { "bottomCenter" : vector(-105, -25, -1) * millimeter, "topCenter" : vector(-105, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o112", { "bottomCenter" : vector(-105, -15, -1) * millimeter, "topCenter" : vector(-105, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o113", { "bottomCenter" : vector(-105, -5, -1) * millimeter, "topCenter" : vector(-105, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o114", { "bottomCenter" : vector(-105, 5, -1) * millimeter, "topCenter" : vector(-105, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o115", { "bottomCenter" : vector(-105, 15, -1) * millimeter, "topCenter" : vector(-105, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o116", { "bottomCenter" : vector(-105, 25, -1) * millimeter, "topCenter" : vector(-105, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o117", { "bottomCenter" : vector(-105, 35, -1) * millimeter, "topCenter" : vector(-105, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o118", { "bottomCenter" : vector(-105, 45, -1) * millimeter, "topCenter" : vector(-105, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o119", { "bottomCenter" : vector(-95, -145, -1) * millimeter, "topCenter" : vector(-95, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o120", { "bottomCenter" : vector(-95, -135, -1) * millimeter, "topCenter" : vector(-95, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o121", { "bottomCenter" : vector(-95, -125, -1) * millimeter, "topCenter" : vector(-95, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o122", { "bottomCenter" : vector(-95, -115, -1) * millimeter, "topCenter" : vector(-95, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o123", { "bottomCenter" : vector(-95, -105, -1) * millimeter, "topCenter" : vector(-95, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o124", { "bottomCenter" : vector(-95, -95, -1) * millimeter, "topCenter" : vector(-95, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o125", { "bottomCenter" : vector(-95, -85, -1) * millimeter, "topCenter" : vector(-95, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o126", { "bottomCenter" : vector(-95, -75, -1) * millimeter, "topCenter" : vector(-95, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o127", { "bottomCenter" : vector(-95, -65, -1) * millimeter, "topCenter" : vector(-95, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o128", { "bottomCenter" : vector(-95, -55, -1) * millimeter, "topCenter" : vector(-95, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o129", { "bottomCenter" : vector(-95, -45, -1) * millimeter, "topCenter" : vector(-95, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o130", { "bottomCenter" : vector(-95, -35, -1) * millimeter, "topCenter" : vector(-95, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o131", { "bottomCenter" : vector(-95, -25, -1) * millimeter, "topCenter" : vector(-95, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o132", { "bottomCenter" : vector(-95, -15, -1) * millimeter, "topCenter" : vector(-95, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o133", { "bottomCenter" : vector(-95, -5, -1) * millimeter, "topCenter" : vector(-95, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o134", { "bottomCenter" : vector(-95, 5, -1) * millimeter, "topCenter" : vector(-95, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o135", { "bottomCenter" : vector(-95, 15, -1) * millimeter, "topCenter" : vector(-95, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o136", { "bottomCenter" : vector(-95, 25, -1) * millimeter, "topCenter" : vector(-95, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o137", { "bottomCenter" : vector(-95, 35, -1) * millimeter, "topCenter" : vector(-95, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o138", { "bottomCenter" : vector(-95, 45, -1) * millimeter, "topCenter" : vector(-95, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o139", { "bottomCenter" : vector(-85, -145, -1) * millimeter, "topCenter" : vector(-85, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o140", { "bottomCenter" : vector(-85, -135, -1) * millimeter, "topCenter" : vector(-85, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o141", { "bottomCenter" : vector(-85, -125, -1) * millimeter, "topCenter" : vector(-85, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o142", { "bottomCenter" : vector(-85, -115, -1) * millimeter, "topCenter" : vector(-85, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o143", { "bottomCenter" : vector(-85, -105, -1) * millimeter, "topCenter" : vector(-85, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o144", { "bottomCenter" : vector(-85, -95, -1) * millimeter, "topCenter" : vector(-85, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o145", { "bottomCenter" : vector(-85, -85, -1) * millimeter, "topCenter" : vector(-85, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o146", { "bottomCenter" : vector(-85, -75, -1) * millimeter, "topCenter" : vector(-85, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o147", { "bottomCenter" : vector(-85, -65, -1) * millimeter, "topCenter" : vector(-85, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o148", { "bottomCenter" : vector(-85, -55, -1) * millimeter, "topCenter" : vector(-85, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o149", { "bottomCenter" : vector(-85, -45, -1) * millimeter, "topCenter" : vector(-85, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o150", { "bottomCenter" : vector(-85, -35, -1) * millimeter, "topCenter" : vector(-85, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o151", { "bottomCenter" : vector(-85, -25, -1) * millimeter, "topCenter" : vector(-85, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o152", { "bottomCenter" : vector(-85, -15, -1) * millimeter, "topCenter" : vector(-85, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o153", { "bottomCenter" : vector(-85, -5, -1) * millimeter, "topCenter" : vector(-85, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o154", { "bottomCenter" : vector(-85, 5, -1) * millimeter, "topCenter" : vector(-85, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o155", { "bottomCenter" : vector(-85, 15, -1) * millimeter, "topCenter" : vector(-85, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o156", { "bottomCenter" : vector(-85, 25, -1) * millimeter, "topCenter" : vector(-85, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o157", { "bottomCenter" : vector(-85, 35, -1) * millimeter, "topCenter" : vector(-85, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o158", { "bottomCenter" : vector(-85, 45, -1) * millimeter, "topCenter" : vector(-85, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o159", { "bottomCenter" : vector(-75, -145, -1) * millimeter, "topCenter" : vector(-75, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o160", { "bottomCenter" : vector(-75, -135, -1) * millimeter, "topCenter" : vector(-75, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o161", { "bottomCenter" : vector(-75, -125, -1) * millimeter, "topCenter" : vector(-75, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o162", { "bottomCenter" : vector(-75, -115, -1) * millimeter, "topCenter" : vector(-75, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o163", { "bottomCenter" : vector(-75, -105, -1) * millimeter, "topCenter" : vector(-75, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o164", { "bottomCenter" : vector(-75, -95, -1) * millimeter, "topCenter" : vector(-75, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o165", { "bottomCenter" : vector(-75, -85, -1) * millimeter, "topCenter" : vector(-75, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o166", { "bottomCenter" : vector(-75, -75, -1) * millimeter, "topCenter" : vector(-75, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o167", { "bottomCenter" : vector(-75, -65, -1) * millimeter, "topCenter" : vector(-75, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o168", { "bottomCenter" : vector(-75, -55, -1) * millimeter, "topCenter" : vector(-75, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o169", { "bottomCenter" : vector(-75, -45, -1) * millimeter, "topCenter" : vector(-75, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o170", { "bottomCenter" : vector(-75, -35, -1) * millimeter, "topCenter" : vector(-75, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o171", { "bottomCenter" : vector(-75, -25, -1) * millimeter, "topCenter" : vector(-75, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o172", { "bottomCenter" : vector(-75, -15, -1) * millimeter, "topCenter" : vector(-75, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o173", { "bottomCenter" : vector(-75, -5, -1) * millimeter, "topCenter" : vector(-75, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o174", { "bottomCenter" : vector(-75, 5, -1) * millimeter, "topCenter" : vector(-75, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o175", { "bottomCenter" : vector(-75, 15, -1) * millimeter, "topCenter" : vector(-75, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o176", { "bottomCenter" : vector(-75, 25, -1) * millimeter, "topCenter" : vector(-75, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o177", { "bottomCenter" : vector(-75, 35, -1) * millimeter, "topCenter" : vector(-75, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o178", { "bottomCenter" : vector(-75, 45, -1) * millimeter, "topCenter" : vector(-75, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o179", { "bottomCenter" : vector(-65, -145, -1) * millimeter, "topCenter" : vector(-65, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o180", { "bottomCenter" : vector(-65, -135, -1) * millimeter, "topCenter" : vector(-65, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o181", { "bottomCenter" : vector(-65, -125, -1) * millimeter, "topCenter" : vector(-65, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o182", { "bottomCenter" : vector(-65, -115, -1) * millimeter, "topCenter" : vector(-65, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o183", { "bottomCenter" : vector(-65, -105, -1) * millimeter, "topCenter" : vector(-65, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o184", { "bottomCenter" : vector(-65, -95, -1) * millimeter, "topCenter" : vector(-65, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o185", { "bottomCenter" : vector(-65, -85, -1) * millimeter, "topCenter" : vector(-65, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o186", { "bottomCenter" : vector(-65, -75, -1) * millimeter, "topCenter" : vector(-65, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o187", { "bottomCenter" : vector(-65, -65, -1) * millimeter, "topCenter" : vector(-65, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o188", { "bottomCenter" : vector(-65, -55, -1) * millimeter, "topCenter" : vector(-65, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o189", { "bottomCenter" : vector(-65, -45, -1) * millimeter, "topCenter" : vector(-65, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o190", { "bottomCenter" : vector(-65, -35, -1) * millimeter, "topCenter" : vector(-65, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o191", { "bottomCenter" : vector(-65, -25, -1) * millimeter, "topCenter" : vector(-65, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o192", { "bottomCenter" : vector(-65, -15, -1) * millimeter, "topCenter" : vector(-65, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o193", { "bottomCenter" : vector(-65, -5, -1) * millimeter, "topCenter" : vector(-65, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o194", { "bottomCenter" : vector(-65, 5, -1) * millimeter, "topCenter" : vector(-65, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o195", { "bottomCenter" : vector(-65, 15, -1) * millimeter, "topCenter" : vector(-65, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o196", { "bottomCenter" : vector(-65, 25, -1) * millimeter, "topCenter" : vector(-65, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o197", { "bottomCenter" : vector(-65, 35, -1) * millimeter, "topCenter" : vector(-65, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o198", { "bottomCenter" : vector(-65, 45, -1) * millimeter, "topCenter" : vector(-65, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o199", { "bottomCenter" : vector(-55, -145, -1) * millimeter, "topCenter" : vector(-55, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o200", { "bottomCenter" : vector(-55, -135, -1) * millimeter, "topCenter" : vector(-55, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o201", { "bottomCenter" : vector(-55, -125, -1) * millimeter, "topCenter" : vector(-55, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o202", { "bottomCenter" : vector(-55, -115, -1) * millimeter, "topCenter" : vector(-55, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o203", { "bottomCenter" : vector(-55, -105, -1) * millimeter, "topCenter" : vector(-55, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o204", { "bottomCenter" : vector(-55, -95, -1) * millimeter, "topCenter" : vector(-55, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o205", { "bottomCenter" : vector(-55, -85, -1) * millimeter, "topCenter" : vector(-55, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o206", { "bottomCenter" : vector(-55, -75, -1) * millimeter, "topCenter" : vector(-55, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o207", { "bottomCenter" : vector(-55, -65, -1) * millimeter, "topCenter" : vector(-55, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o208", { "bottomCenter" : vector(-55, -55, -1) * millimeter, "topCenter" : vector(-55, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o209", { "bottomCenter" : vector(-55, -45, -1) * millimeter, "topCenter" : vector(-55, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o210", { "bottomCenter" : vector(-55, -35, -1) * millimeter, "topCenter" : vector(-55, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o211", { "bottomCenter" : vector(-55, -25, -1) * millimeter, "topCenter" : vector(-55, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o212", { "bottomCenter" : vector(-55, -15, -1) * millimeter, "topCenter" : vector(-55, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o213", { "bottomCenter" : vector(-55, -5, -1) * millimeter, "topCenter" : vector(-55, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o214", { "bottomCenter" : vector(-55, 5, -1) * millimeter, "topCenter" : vector(-55, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o215", { "bottomCenter" : vector(-55, 15, -1) * millimeter, "topCenter" : vector(-55, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o216", { "bottomCenter" : vector(-55, 25, -1) * millimeter, "topCenter" : vector(-55, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o217", { "bottomCenter" : vector(-55, 35, -1) * millimeter, "topCenter" : vector(-55, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o218", { "bottomCenter" : vector(-55, 45, -1) * millimeter, "topCenter" : vector(-55, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o219", { "bottomCenter" : vector(-45, -145, -1) * millimeter, "topCenter" : vector(-45, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o220", { "bottomCenter" : vector(-45, -135, -1) * millimeter, "topCenter" : vector(-45, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o221", { "bottomCenter" : vector(-45, -125, -1) * millimeter, "topCenter" : vector(-45, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o222", { "bottomCenter" : vector(-45, -115, -1) * millimeter, "topCenter" : vector(-45, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o223", { "bottomCenter" : vector(-45, -105, -1) * millimeter, "topCenter" : vector(-45, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o224", { "bottomCenter" : vector(-45, -95, -1) * millimeter, "topCenter" : vector(-45, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o225", { "bottomCenter" : vector(-45, -85, -1) * millimeter, "topCenter" : vector(-45, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o226", { "bottomCenter" : vector(-45, -75, -1) * millimeter, "topCenter" : vector(-45, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o227", { "bottomCenter" : vector(-45, -65, -1) * millimeter, "topCenter" : vector(-45, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o228", { "bottomCenter" : vector(-45, -55, -1) * millimeter, "topCenter" : vector(-45, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o229", { "bottomCenter" : vector(-45, -45, -1) * millimeter, "topCenter" : vector(-45, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o230", { "bottomCenter" : vector(-45, -35, -1) * millimeter, "topCenter" : vector(-45, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o231", { "bottomCenter" : vector(-45, -25, -1) * millimeter, "topCenter" : vector(-45, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o232", { "bottomCenter" : vector(-45, -15, -1) * millimeter, "topCenter" : vector(-45, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o233", { "bottomCenter" : vector(-45, -5, -1) * millimeter, "topCenter" : vector(-45, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o234", { "bottomCenter" : vector(-45, 5, -1) * millimeter, "topCenter" : vector(-45, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o235", { "bottomCenter" : vector(-45, 15, -1) * millimeter, "topCenter" : vector(-45, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o236", { "bottomCenter" : vector(-45, 25, -1) * millimeter, "topCenter" : vector(-45, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o237", { "bottomCenter" : vector(-45, 35, -1) * millimeter, "topCenter" : vector(-45, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o238", { "bottomCenter" : vector(-45, 45, -1) * millimeter, "topCenter" : vector(-45, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o239", { "bottomCenter" : vector(-35, -145, -1) * millimeter, "topCenter" : vector(-35, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o240", { "bottomCenter" : vector(-35, -135, -1) * millimeter, "topCenter" : vector(-35, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o241", { "bottomCenter" : vector(-35, -125, -1) * millimeter, "topCenter" : vector(-35, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o242", { "bottomCenter" : vector(-35, -115, -1) * millimeter, "topCenter" : vector(-35, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o243", { "bottomCenter" : vector(-35, -105, -1) * millimeter, "topCenter" : vector(-35, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o244", { "bottomCenter" : vector(-35, -95, -1) * millimeter, "topCenter" : vector(-35, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o245", { "bottomCenter" : vector(-35, -85, -1) * millimeter, "topCenter" : vector(-35, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o246", { "bottomCenter" : vector(-35, -75, -1) * millimeter, "topCenter" : vector(-35, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o247", { "bottomCenter" : vector(-35, -65, -1) * millimeter, "topCenter" : vector(-35, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o248", { "bottomCenter" : vector(-35, -55, -1) * millimeter, "topCenter" : vector(-35, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o249", { "bottomCenter" : vector(-35, -45, -1) * millimeter, "topCenter" : vector(-35, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o250", { "bottomCenter" : vector(-35, -35, -1) * millimeter, "topCenter" : vector(-35, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o251", { "bottomCenter" : vector(-35, -25, -1) * millimeter, "topCenter" : vector(-35, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o252", { "bottomCenter" : vector(-35, -15, -1) * millimeter, "topCenter" : vector(-35, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o253", { "bottomCenter" : vector(-35, -5, -1) * millimeter, "topCenter" : vector(-35, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o254", { "bottomCenter" : vector(-35, 5, -1) * millimeter, "topCenter" : vector(-35, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o255", { "bottomCenter" : vector(-35, 15, -1) * millimeter, "topCenter" : vector(-35, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o256", { "bottomCenter" : vector(-35, 25, -1) * millimeter, "topCenter" : vector(-35, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o257", { "bottomCenter" : vector(-35, 35, -1) * millimeter, "topCenter" : vector(-35, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o258", { "bottomCenter" : vector(-35, 45, -1) * millimeter, "topCenter" : vector(-35, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o259", { "bottomCenter" : vector(-25, -145, -1) * millimeter, "topCenter" : vector(-25, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o260", { "bottomCenter" : vector(-25, -135, -1) * millimeter, "topCenter" : vector(-25, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o261", { "bottomCenter" : vector(-25, -125, -1) * millimeter, "topCenter" : vector(-25, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o262", { "bottomCenter" : vector(-25, -115, -1) * millimeter, "topCenter" : vector(-25, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o263", { "bottomCenter" : vector(-25, -105, -1) * millimeter, "topCenter" : vector(-25, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o264", { "bottomCenter" : vector(-25, -95, -1) * millimeter, "topCenter" : vector(-25, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o265", { "bottomCenter" : vector(-25, -85, -1) * millimeter, "topCenter" : vector(-25, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o266", { "bottomCenter" : vector(-25, -75, -1) * millimeter, "topCenter" : vector(-25, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o267", { "bottomCenter" : vector(-25, -65, -1) * millimeter, "topCenter" : vector(-25, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o268", { "bottomCenter" : vector(-25, -55, -1) * millimeter, "topCenter" : vector(-25, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o269", { "bottomCenter" : vector(-25, -45, -1) * millimeter, "topCenter" : vector(-25, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o270", { "bottomCenter" : vector(-25, -35, -1) * millimeter, "topCenter" : vector(-25, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o271", { "bottomCenter" : vector(-25, -25, -1) * millimeter, "topCenter" : vector(-25, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o272", { "bottomCenter" : vector(-25, -15, -1) * millimeter, "topCenter" : vector(-25, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o273", { "bottomCenter" : vector(-25, -5, -1) * millimeter, "topCenter" : vector(-25, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o274", { "bottomCenter" : vector(-25, 5, -1) * millimeter, "topCenter" : vector(-25, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o275", { "bottomCenter" : vector(-25, 15, -1) * millimeter, "topCenter" : vector(-25, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o276", { "bottomCenter" : vector(-25, 25, -1) * millimeter, "topCenter" : vector(-25, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o277", { "bottomCenter" : vector(-25, 35, -1) * millimeter, "topCenter" : vector(-25, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o278", { "bottomCenter" : vector(-25, 45, -1) * millimeter, "topCenter" : vector(-25, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o279", { "bottomCenter" : vector(-15, -145, -1) * millimeter, "topCenter" : vector(-15, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o280", { "bottomCenter" : vector(-15, -135, -1) * millimeter, "topCenter" : vector(-15, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o281", { "bottomCenter" : vector(-15, -125, -1) * millimeter, "topCenter" : vector(-15, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o282", { "bottomCenter" : vector(-15, -115, -1) * millimeter, "topCenter" : vector(-15, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o283", { "bottomCenter" : vector(-15, -105, -1) * millimeter, "topCenter" : vector(-15, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o284", { "bottomCenter" : vector(-15, -95, -1) * millimeter, "topCenter" : vector(-15, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o285", { "bottomCenter" : vector(-15, -85, -1) * millimeter, "topCenter" : vector(-15, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o286", { "bottomCenter" : vector(-15, -75, -1) * millimeter, "topCenter" : vector(-15, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o287", { "bottomCenter" : vector(-15, -65, -1) * millimeter, "topCenter" : vector(-15, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o288", { "bottomCenter" : vector(-15, -55, -1) * millimeter, "topCenter" : vector(-15, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o289", { "bottomCenter" : vector(-15, -45, -1) * millimeter, "topCenter" : vector(-15, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o290", { "bottomCenter" : vector(-15, -35, -1) * millimeter, "topCenter" : vector(-15, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o291", { "bottomCenter" : vector(-15, -25, -1) * millimeter, "topCenter" : vector(-15, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o292", { "bottomCenter" : vector(-15, -15, -1) * millimeter, "topCenter" : vector(-15, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o293", { "bottomCenter" : vector(-15, -5, -1) * millimeter, "topCenter" : vector(-15, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o294", { "bottomCenter" : vector(-15, 5, -1) * millimeter, "topCenter" : vector(-15, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o295", { "bottomCenter" : vector(-15, 15, -1) * millimeter, "topCenter" : vector(-15, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o296", { "bottomCenter" : vector(-15, 25, -1) * millimeter, "topCenter" : vector(-15, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o297", { "bottomCenter" : vector(-15, 35, -1) * millimeter, "topCenter" : vector(-15, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o298", { "bottomCenter" : vector(-15, 45, -1) * millimeter, "topCenter" : vector(-15, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o299", { "bottomCenter" : vector(-5, -145, -1) * millimeter, "topCenter" : vector(-5, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o300", { "bottomCenter" : vector(-5, -135, -1) * millimeter, "topCenter" : vector(-5, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o301", { "bottomCenter" : vector(-5, -125, -1) * millimeter, "topCenter" : vector(-5, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o302", { "bottomCenter" : vector(-5, -115, -1) * millimeter, "topCenter" : vector(-5, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o303", { "bottomCenter" : vector(-5, -105, -1) * millimeter, "topCenter" : vector(-5, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o304", { "bottomCenter" : vector(-5, -95, -1) * millimeter, "topCenter" : vector(-5, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o305", { "bottomCenter" : vector(-5, -85, -1) * millimeter, "topCenter" : vector(-5, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o306", { "bottomCenter" : vector(-5, -75, -1) * millimeter, "topCenter" : vector(-5, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o307", { "bottomCenter" : vector(-5, -65, -1) * millimeter, "topCenter" : vector(-5, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o308", { "bottomCenter" : vector(-5, -55, -1) * millimeter, "topCenter" : vector(-5, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o309", { "bottomCenter" : vector(-5, -45, -1) * millimeter, "topCenter" : vector(-5, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o310", { "bottomCenter" : vector(-5, -35, -1) * millimeter, "topCenter" : vector(-5, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o311", { "bottomCenter" : vector(-5, -25, -1) * millimeter, "topCenter" : vector(-5, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o312", { "bottomCenter" : vector(-5, -15, -1) * millimeter, "topCenter" : vector(-5, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o313", { "bottomCenter" : vector(-5, -5, -1) * millimeter, "topCenter" : vector(-5, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o314", { "bottomCenter" : vector(-5, 5, -1) * millimeter, "topCenter" : vector(-5, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o315", { "bottomCenter" : vector(-5, 15, -1) * millimeter, "topCenter" : vector(-5, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o316", { "bottomCenter" : vector(-5, 25, -1) * millimeter, "topCenter" : vector(-5, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o317", { "bottomCenter" : vector(-5, 35, -1) * millimeter, "topCenter" : vector(-5, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o318", { "bottomCenter" : vector(-5, 45, -1) * millimeter, "topCenter" : vector(-5, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o319", { "bottomCenter" : vector(15, -145, -1) * millimeter, "topCenter" : vector(15, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o320", { "bottomCenter" : vector(15, -135, -1) * millimeter, "topCenter" : vector(15, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o321", { "bottomCenter" : vector(15, -125, -1) * millimeter, "topCenter" : vector(15, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o322", { "bottomCenter" : vector(15, -115, -1) * millimeter, "topCenter" : vector(15, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o323", { "bottomCenter" : vector(15, -105, -1) * millimeter, "topCenter" : vector(15, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o324", { "bottomCenter" : vector(15, -95, -1) * millimeter, "topCenter" : vector(15, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o325", { "bottomCenter" : vector(15, -85, -1) * millimeter, "topCenter" : vector(15, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o326", { "bottomCenter" : vector(15, -75, -1) * millimeter, "topCenter" : vector(15, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o327", { "bottomCenter" : vector(15, -65, -1) * millimeter, "topCenter" : vector(15, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o328", { "bottomCenter" : vector(15, -55, -1) * millimeter, "topCenter" : vector(15, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o329", { "bottomCenter" : vector(15, -45, -1) * millimeter, "topCenter" : vector(15, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o330", { "bottomCenter" : vector(15, -35, -1) * millimeter, "topCenter" : vector(15, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o331", { "bottomCenter" : vector(15, -25, -1) * millimeter, "topCenter" : vector(15, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o332", { "bottomCenter" : vector(15, -15, -1) * millimeter, "topCenter" : vector(15, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o333", { "bottomCenter" : vector(15, -5, -1) * millimeter, "topCenter" : vector(15, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o334", { "bottomCenter" : vector(15, 5, -1) * millimeter, "topCenter" : vector(15, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o335", { "bottomCenter" : vector(15, 15, -1) * millimeter, "topCenter" : vector(15, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o336", { "bottomCenter" : vector(15, 25, -1) * millimeter, "topCenter" : vector(15, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o337", { "bottomCenter" : vector(15, 35, -1) * millimeter, "topCenter" : vector(15, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o338", { "bottomCenter" : vector(15, 45, -1) * millimeter, "topCenter" : vector(15, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o339", { "bottomCenter" : vector(25, -145, -1) * millimeter, "topCenter" : vector(25, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o340", { "bottomCenter" : vector(25, -135, -1) * millimeter, "topCenter" : vector(25, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o341", { "bottomCenter" : vector(25, -125, -1) * millimeter, "topCenter" : vector(25, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o342", { "bottomCenter" : vector(25, -115, -1) * millimeter, "topCenter" : vector(25, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o343", { "bottomCenter" : vector(25, -105, -1) * millimeter, "topCenter" : vector(25, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o344", { "bottomCenter" : vector(25, -95, -1) * millimeter, "topCenter" : vector(25, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o345", { "bottomCenter" : vector(25, -85, -1) * millimeter, "topCenter" : vector(25, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o346", { "bottomCenter" : vector(25, -75, -1) * millimeter, "topCenter" : vector(25, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o347", { "bottomCenter" : vector(25, -65, -1) * millimeter, "topCenter" : vector(25, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o348", { "bottomCenter" : vector(25, -55, -1) * millimeter, "topCenter" : vector(25, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o349", { "bottomCenter" : vector(25, -45, -1) * millimeter, "topCenter" : vector(25, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o350", { "bottomCenter" : vector(25, -35, -1) * millimeter, "topCenter" : vector(25, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o351", { "bottomCenter" : vector(25, -25, -1) * millimeter, "topCenter" : vector(25, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o352", { "bottomCenter" : vector(25, -15, -1) * millimeter, "topCenter" : vector(25, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o353", { "bottomCenter" : vector(25, -5, -1) * millimeter, "topCenter" : vector(25, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o354", { "bottomCenter" : vector(25, 5, -1) * millimeter, "topCenter" : vector(25, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o355", { "bottomCenter" : vector(25, 15, -1) * millimeter, "topCenter" : vector(25, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o356", { "bottomCenter" : vector(25, 25, -1) * millimeter, "topCenter" : vector(25, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o357", { "bottomCenter" : vector(25, 35, -1) * millimeter, "topCenter" : vector(25, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o358", { "bottomCenter" : vector(25, 45, -1) * millimeter, "topCenter" : vector(25, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o359", { "bottomCenter" : vector(35, -145, -1) * millimeter, "topCenter" : vector(35, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o360", { "bottomCenter" : vector(35, -135, -1) * millimeter, "topCenter" : vector(35, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o361", { "bottomCenter" : vector(35, -125, -1) * millimeter, "topCenter" : vector(35, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o362", { "bottomCenter" : vector(35, -115, -1) * millimeter, "topCenter" : vector(35, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o363", { "bottomCenter" : vector(35, -105, -1) * millimeter, "topCenter" : vector(35, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o364", { "bottomCenter" : vector(35, -95, -1) * millimeter, "topCenter" : vector(35, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o365", { "bottomCenter" : vector(35, -85, -1) * millimeter, "topCenter" : vector(35, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o366", { "bottomCenter" : vector(35, -75, -1) * millimeter, "topCenter" : vector(35, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o367", { "bottomCenter" : vector(35, -65, -1) * millimeter, "topCenter" : vector(35, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o368", { "bottomCenter" : vector(35, -55, -1) * millimeter, "topCenter" : vector(35, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o369", { "bottomCenter" : vector(35, -45, -1) * millimeter, "topCenter" : vector(35, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o370", { "bottomCenter" : vector(35, -35, -1) * millimeter, "topCenter" : vector(35, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o371", { "bottomCenter" : vector(35, -25, -1) * millimeter, "topCenter" : vector(35, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o372", { "bottomCenter" : vector(35, -15, -1) * millimeter, "topCenter" : vector(35, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o373", { "bottomCenter" : vector(35, -5, -1) * millimeter, "topCenter" : vector(35, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o374", { "bottomCenter" : vector(35, 5, -1) * millimeter, "topCenter" : vector(35, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o375", { "bottomCenter" : vector(35, 15, -1) * millimeter, "topCenter" : vector(35, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o376", { "bottomCenter" : vector(35, 25, -1) * millimeter, "topCenter" : vector(35, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o377", { "bottomCenter" : vector(35, 35, -1) * millimeter, "topCenter" : vector(35, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o378", { "bottomCenter" : vector(35, 45, -1) * millimeter, "topCenter" : vector(35, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o379", { "bottomCenter" : vector(45, -145, -1) * millimeter, "topCenter" : vector(45, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o380", { "bottomCenter" : vector(45, -135, -1) * millimeter, "topCenter" : vector(45, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o381", { "bottomCenter" : vector(45, -125, -1) * millimeter, "topCenter" : vector(45, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o382", { "bottomCenter" : vector(45, -115, -1) * millimeter, "topCenter" : vector(45, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o383", { "bottomCenter" : vector(45, -105, -1) * millimeter, "topCenter" : vector(45, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o384", { "bottomCenter" : vector(45, -95, -1) * millimeter, "topCenter" : vector(45, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o385", { "bottomCenter" : vector(45, -85, -1) * millimeter, "topCenter" : vector(45, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o386", { "bottomCenter" : vector(45, -75, -1) * millimeter, "topCenter" : vector(45, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o387", { "bottomCenter" : vector(45, -65, -1) * millimeter, "topCenter" : vector(45, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o388", { "bottomCenter" : vector(45, -55, -1) * millimeter, "topCenter" : vector(45, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o389", { "bottomCenter" : vector(45, -45, -1) * millimeter, "topCenter" : vector(45, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o390", { "bottomCenter" : vector(45, -35, -1) * millimeter, "topCenter" : vector(45, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o391", { "bottomCenter" : vector(45, -25, -1) * millimeter, "topCenter" : vector(45, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o392", { "bottomCenter" : vector(45, -15, -1) * millimeter, "topCenter" : vector(45, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o393", { "bottomCenter" : vector(45, -5, -1) * millimeter, "topCenter" : vector(45, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o394", { "bottomCenter" : vector(45, 5, -1) * millimeter, "topCenter" : vector(45, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o395", { "bottomCenter" : vector(45, 15, -1) * millimeter, "topCenter" : vector(45, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o396", { "bottomCenter" : vector(45, 25, -1) * millimeter, "topCenter" : vector(45, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o397", { "bottomCenter" : vector(45, 35, -1) * millimeter, "topCenter" : vector(45, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o398", { "bottomCenter" : vector(45, 45, -1) * millimeter, "topCenter" : vector(45, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o399", { "bottomCenter" : vector(55, -145, -1) * millimeter, "topCenter" : vector(55, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o400", { "bottomCenter" : vector(55, -135, -1) * millimeter, "topCenter" : vector(55, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o401", { "bottomCenter" : vector(55, -125, -1) * millimeter, "topCenter" : vector(55, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o402", { "bottomCenter" : vector(55, -115, -1) * millimeter, "topCenter" : vector(55, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o403", { "bottomCenter" : vector(55, -105, -1) * millimeter, "topCenter" : vector(55, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o404", { "bottomCenter" : vector(55, -95, -1) * millimeter, "topCenter" : vector(55, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o405", { "bottomCenter" : vector(55, -85, -1) * millimeter, "topCenter" : vector(55, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o406", { "bottomCenter" : vector(55, -75, -1) * millimeter, "topCenter" : vector(55, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o407", { "bottomCenter" : vector(55, -65, -1) * millimeter, "topCenter" : vector(55, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o408", { "bottomCenter" : vector(55, -55, -1) * millimeter, "topCenter" : vector(55, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o409", { "bottomCenter" : vector(55, -45, -1) * millimeter, "topCenter" : vector(55, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o410", { "bottomCenter" : vector(55, -35, -1) * millimeter, "topCenter" : vector(55, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o411", { "bottomCenter" : vector(55, -25, -1) * millimeter, "topCenter" : vector(55, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o412", { "bottomCenter" : vector(55, -15, -1) * millimeter, "topCenter" : vector(55, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o413", { "bottomCenter" : vector(55, -5, -1) * millimeter, "topCenter" : vector(55, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o414", { "bottomCenter" : vector(55, 5, -1) * millimeter, "topCenter" : vector(55, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o415", { "bottomCenter" : vector(55, 15, -1) * millimeter, "topCenter" : vector(55, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o416", { "bottomCenter" : vector(55, 25, -1) * millimeter, "topCenter" : vector(55, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o417", { "bottomCenter" : vector(55, 35, -1) * millimeter, "topCenter" : vector(55, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o418", { "bottomCenter" : vector(55, 45, -1) * millimeter, "topCenter" : vector(55, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o419", { "bottomCenter" : vector(65, -145, -1) * millimeter, "topCenter" : vector(65, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o420", { "bottomCenter" : vector(65, -135, -1) * millimeter, "topCenter" : vector(65, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o421", { "bottomCenter" : vector(65, -125, -1) * millimeter, "topCenter" : vector(65, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o422", { "bottomCenter" : vector(65, -115, -1) * millimeter, "topCenter" : vector(65, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o423", { "bottomCenter" : vector(65, -105, -1) * millimeter, "topCenter" : vector(65, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o424", { "bottomCenter" : vector(65, -95, -1) * millimeter, "topCenter" : vector(65, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o425", { "bottomCenter" : vector(65, -85, -1) * millimeter, "topCenter" : vector(65, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o426", { "bottomCenter" : vector(65, -75, -1) * millimeter, "topCenter" : vector(65, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o427", { "bottomCenter" : vector(65, -65, -1) * millimeter, "topCenter" : vector(65, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o428", { "bottomCenter" : vector(65, -55, -1) * millimeter, "topCenter" : vector(65, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o429", { "bottomCenter" : vector(65, -45, -1) * millimeter, "topCenter" : vector(65, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o430", { "bottomCenter" : vector(65, -35, -1) * millimeter, "topCenter" : vector(65, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o431", { "bottomCenter" : vector(65, -25, -1) * millimeter, "topCenter" : vector(65, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o432", { "bottomCenter" : vector(65, -15, -1) * millimeter, "topCenter" : vector(65, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o433", { "bottomCenter" : vector(65, -5, -1) * millimeter, "topCenter" : vector(65, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o434", { "bottomCenter" : vector(65, 5, -1) * millimeter, "topCenter" : vector(65, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o435", { "bottomCenter" : vector(65, 15, -1) * millimeter, "topCenter" : vector(65, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o436", { "bottomCenter" : vector(65, 25, -1) * millimeter, "topCenter" : vector(65, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o437", { "bottomCenter" : vector(65, 35, -1) * millimeter, "topCenter" : vector(65, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o438", { "bottomCenter" : vector(65, 45, -1) * millimeter, "topCenter" : vector(65, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o439", { "bottomCenter" : vector(75, -145, -1) * millimeter, "topCenter" : vector(75, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o440", { "bottomCenter" : vector(75, -135, -1) * millimeter, "topCenter" : vector(75, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o441", { "bottomCenter" : vector(75, -125, -1) * millimeter, "topCenter" : vector(75, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o442", { "bottomCenter" : vector(75, -115, -1) * millimeter, "topCenter" : vector(75, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o443", { "bottomCenter" : vector(75, -105, -1) * millimeter, "topCenter" : vector(75, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o444", { "bottomCenter" : vector(75, -95, -1) * millimeter, "topCenter" : vector(75, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o445", { "bottomCenter" : vector(75, -85, -1) * millimeter, "topCenter" : vector(75, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o446", { "bottomCenter" : vector(75, -75, -1) * millimeter, "topCenter" : vector(75, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o447", { "bottomCenter" : vector(75, -65, -1) * millimeter, "topCenter" : vector(75, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o448", { "bottomCenter" : vector(75, -55, -1) * millimeter, "topCenter" : vector(75, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o449", { "bottomCenter" : vector(75, -45, -1) * millimeter, "topCenter" : vector(75, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o450", { "bottomCenter" : vector(75, -35, -1) * millimeter, "topCenter" : vector(75, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o451", { "bottomCenter" : vector(75, -25, -1) * millimeter, "topCenter" : vector(75, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o452", { "bottomCenter" : vector(75, -15, -1) * millimeter, "topCenter" : vector(75, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o453", { "bottomCenter" : vector(75, -5, -1) * millimeter, "topCenter" : vector(75, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o454", { "bottomCenter" : vector(75, 5, -1) * millimeter, "topCenter" : vector(75, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o455", { "bottomCenter" : vector(75, 15, -1) * millimeter, "topCenter" : vector(75, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o456", { "bottomCenter" : vector(75, 25, -1) * millimeter, "topCenter" : vector(75, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o457", { "bottomCenter" : vector(75, 35, -1) * millimeter, "topCenter" : vector(75, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o458", { "bottomCenter" : vector(75, 45, -1) * millimeter, "topCenter" : vector(75, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o459", { "bottomCenter" : vector(85, -145, -1) * millimeter, "topCenter" : vector(85, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o460", { "bottomCenter" : vector(85, -135, -1) * millimeter, "topCenter" : vector(85, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o461", { "bottomCenter" : vector(85, -125, -1) * millimeter, "topCenter" : vector(85, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o462", { "bottomCenter" : vector(85, -115, -1) * millimeter, "topCenter" : vector(85, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o463", { "bottomCenter" : vector(85, -105, -1) * millimeter, "topCenter" : vector(85, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o464", { "bottomCenter" : vector(85, -95, -1) * millimeter, "topCenter" : vector(85, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o465", { "bottomCenter" : vector(85, -85, -1) * millimeter, "topCenter" : vector(85, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o466", { "bottomCenter" : vector(85, -75, -1) * millimeter, "topCenter" : vector(85, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o467", { "bottomCenter" : vector(85, -65, -1) * millimeter, "topCenter" : vector(85, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o468", { "bottomCenter" : vector(85, -55, -1) * millimeter, "topCenter" : vector(85, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o469", { "bottomCenter" : vector(85, -45, -1) * millimeter, "topCenter" : vector(85, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o470", { "bottomCenter" : vector(85, -35, -1) * millimeter, "topCenter" : vector(85, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o471", { "bottomCenter" : vector(85, -25, -1) * millimeter, "topCenter" : vector(85, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o472", { "bottomCenter" : vector(85, -15, -1) * millimeter, "topCenter" : vector(85, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o473", { "bottomCenter" : vector(85, -5, -1) * millimeter, "topCenter" : vector(85, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o474", { "bottomCenter" : vector(85, 5, -1) * millimeter, "topCenter" : vector(85, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o475", { "bottomCenter" : vector(85, 15, -1) * millimeter, "topCenter" : vector(85, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o476", { "bottomCenter" : vector(85, 25, -1) * millimeter, "topCenter" : vector(85, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o477", { "bottomCenter" : vector(85, 35, -1) * millimeter, "topCenter" : vector(85, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o478", { "bottomCenter" : vector(85, 45, -1) * millimeter, "topCenter" : vector(85, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o479", { "bottomCenter" : vector(95, -145, -1) * millimeter, "topCenter" : vector(95, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o480", { "bottomCenter" : vector(95, -135, -1) * millimeter, "topCenter" : vector(95, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o481", { "bottomCenter" : vector(95, -125, -1) * millimeter, "topCenter" : vector(95, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o482", { "bottomCenter" : vector(95, -115, -1) * millimeter, "topCenter" : vector(95, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o483", { "bottomCenter" : vector(95, -105, -1) * millimeter, "topCenter" : vector(95, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o484", { "bottomCenter" : vector(95, -95, -1) * millimeter, "topCenter" : vector(95, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o485", { "bottomCenter" : vector(95, -85, -1) * millimeter, "topCenter" : vector(95, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o486", { "bottomCenter" : vector(95, -75, -1) * millimeter, "topCenter" : vector(95, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o487", { "bottomCenter" : vector(95, -65, -1) * millimeter, "topCenter" : vector(95, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o488", { "bottomCenter" : vector(95, -55, -1) * millimeter, "topCenter" : vector(95, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o489", { "bottomCenter" : vector(95, -45, -1) * millimeter, "topCenter" : vector(95, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o490", { "bottomCenter" : vector(95, -35, -1) * millimeter, "topCenter" : vector(95, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o491", { "bottomCenter" : vector(95, -25, -1) * millimeter, "topCenter" : vector(95, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o492", { "bottomCenter" : vector(95, -15, -1) * millimeter, "topCenter" : vector(95, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o493", { "bottomCenter" : vector(95, -5, -1) * millimeter, "topCenter" : vector(95, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o494", { "bottomCenter" : vector(95, 5, -1) * millimeter, "topCenter" : vector(95, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o495", { "bottomCenter" : vector(95, 15, -1) * millimeter, "topCenter" : vector(95, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o496", { "bottomCenter" : vector(95, 25, -1) * millimeter, "topCenter" : vector(95, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o497", { "bottomCenter" : vector(95, 35, -1) * millimeter, "topCenter" : vector(95, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o498", { "bottomCenter" : vector(95, 45, -1) * millimeter, "topCenter" : vector(95, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o499", { "bottomCenter" : vector(105, -145, -1) * millimeter, "topCenter" : vector(105, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o500", { "bottomCenter" : vector(105, -135, -1) * millimeter, "topCenter" : vector(105, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o501", { "bottomCenter" : vector(105, -125, -1) * millimeter, "topCenter" : vector(105, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o502", { "bottomCenter" : vector(105, -115, -1) * millimeter, "topCenter" : vector(105, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o503", { "bottomCenter" : vector(105, -105, -1) * millimeter, "topCenter" : vector(105, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o504", { "bottomCenter" : vector(105, -95, -1) * millimeter, "topCenter" : vector(105, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o505", { "bottomCenter" : vector(105, -85, -1) * millimeter, "topCenter" : vector(105, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o506", { "bottomCenter" : vector(105, -75, -1) * millimeter, "topCenter" : vector(105, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o507", { "bottomCenter" : vector(105, -65, -1) * millimeter, "topCenter" : vector(105, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o508", { "bottomCenter" : vector(105, -55, -1) * millimeter, "topCenter" : vector(105, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o509", { "bottomCenter" : vector(105, -45, -1) * millimeter, "topCenter" : vector(105, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o510", { "bottomCenter" : vector(105, -35, -1) * millimeter, "topCenter" : vector(105, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o511", { "bottomCenter" : vector(105, -25, -1) * millimeter, "topCenter" : vector(105, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o512", { "bottomCenter" : vector(105, -15, -1) * millimeter, "topCenter" : vector(105, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o513", { "bottomCenter" : vector(105, -5, -1) * millimeter, "topCenter" : vector(105, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o514", { "bottomCenter" : vector(105, 5, -1) * millimeter, "topCenter" : vector(105, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o515", { "bottomCenter" : vector(105, 15, -1) * millimeter, "topCenter" : vector(105, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o516", { "bottomCenter" : vector(105, 25, -1) * millimeter, "topCenter" : vector(105, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o517", { "bottomCenter" : vector(105, 35, -1) * millimeter, "topCenter" : vector(105, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o518", { "bottomCenter" : vector(105, 45, -1) * millimeter, "topCenter" : vector(105, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o519", { "bottomCenter" : vector(115, -145, -1) * millimeter, "topCenter" : vector(115, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o520", { "bottomCenter" : vector(115, -135, -1) * millimeter, "topCenter" : vector(115, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o521", { "bottomCenter" : vector(115, -125, -1) * millimeter, "topCenter" : vector(115, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o522", { "bottomCenter" : vector(115, -115, -1) * millimeter, "topCenter" : vector(115, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o523", { "bottomCenter" : vector(115, -105, -1) * millimeter, "topCenter" : vector(115, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o524", { "bottomCenter" : vector(115, -95, -1) * millimeter, "topCenter" : vector(115, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o525", { "bottomCenter" : vector(115, -85, -1) * millimeter, "topCenter" : vector(115, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o526", { "bottomCenter" : vector(115, -75, -1) * millimeter, "topCenter" : vector(115, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o527", { "bottomCenter" : vector(115, -65, -1) * millimeter, "topCenter" : vector(115, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o528", { "bottomCenter" : vector(115, -55, -1) * millimeter, "topCenter" : vector(115, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o529", { "bottomCenter" : vector(115, -45, -1) * millimeter, "topCenter" : vector(115, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o530", { "bottomCenter" : vector(115, -35, -1) * millimeter, "topCenter" : vector(115, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o531", { "bottomCenter" : vector(115, -25, -1) * millimeter, "topCenter" : vector(115, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o532", { "bottomCenter" : vector(115, -15, -1) * millimeter, "topCenter" : vector(115, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o533", { "bottomCenter" : vector(115, -5, -1) * millimeter, "topCenter" : vector(115, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o534", { "bottomCenter" : vector(115, 5, -1) * millimeter, "topCenter" : vector(115, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o535", { "bottomCenter" : vector(115, 15, -1) * millimeter, "topCenter" : vector(115, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o536", { "bottomCenter" : vector(115, 25, -1) * millimeter, "topCenter" : vector(115, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o537", { "bottomCenter" : vector(115, 35, -1) * millimeter, "topCenter" : vector(115, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o538", { "bottomCenter" : vector(115, 45, -1) * millimeter, "topCenter" : vector(115, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o539", { "bottomCenter" : vector(125, -145, -1) * millimeter, "topCenter" : vector(125, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o540", { "bottomCenter" : vector(125, -135, -1) * millimeter, "topCenter" : vector(125, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o541", { "bottomCenter" : vector(125, -125, -1) * millimeter, "topCenter" : vector(125, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o542", { "bottomCenter" : vector(125, -115, -1) * millimeter, "topCenter" : vector(125, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o543", { "bottomCenter" : vector(125, -105, -1) * millimeter, "topCenter" : vector(125, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o544", { "bottomCenter" : vector(125, -95, -1) * millimeter, "topCenter" : vector(125, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o545", { "bottomCenter" : vector(125, -85, -1) * millimeter, "topCenter" : vector(125, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o546", { "bottomCenter" : vector(125, -75, -1) * millimeter, "topCenter" : vector(125, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o547", { "bottomCenter" : vector(125, -65, -1) * millimeter, "topCenter" : vector(125, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o548", { "bottomCenter" : vector(125, -55, -1) * millimeter, "topCenter" : vector(125, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o549", { "bottomCenter" : vector(125, -45, -1) * millimeter, "topCenter" : vector(125, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o550", { "bottomCenter" : vector(125, -35, -1) * millimeter, "topCenter" : vector(125, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o551", { "bottomCenter" : vector(125, -25, -1) * millimeter, "topCenter" : vector(125, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o552", { "bottomCenter" : vector(125, -15, -1) * millimeter, "topCenter" : vector(125, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o553", { "bottomCenter" : vector(125, -5, -1) * millimeter, "topCenter" : vector(125, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o554", { "bottomCenter" : vector(125, 5, -1) * millimeter, "topCenter" : vector(125, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o555", { "bottomCenter" : vector(125, 15, -1) * millimeter, "topCenter" : vector(125, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o556", { "bottomCenter" : vector(125, 25, -1) * millimeter, "topCenter" : vector(125, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o557", { "bottomCenter" : vector(125, 35, -1) * millimeter, "topCenter" : vector(125, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o558", { "bottomCenter" : vector(125, 45, -1) * millimeter, "topCenter" : vector(125, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o559", { "bottomCenter" : vector(135, -145, -1) * millimeter, "topCenter" : vector(135, -145, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o560", { "bottomCenter" : vector(135, -135, -1) * millimeter, "topCenter" : vector(135, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o561", { "bottomCenter" : vector(135, -125, -1) * millimeter, "topCenter" : vector(135, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o562", { "bottomCenter" : vector(135, -115, -1) * millimeter, "topCenter" : vector(135, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o563", { "bottomCenter" : vector(135, -105, -1) * millimeter, "topCenter" : vector(135, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o564", { "bottomCenter" : vector(135, -95, -1) * millimeter, "topCenter" : vector(135, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o565", { "bottomCenter" : vector(135, -85, -1) * millimeter, "topCenter" : vector(135, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o566", { "bottomCenter" : vector(135, -75, -1) * millimeter, "topCenter" : vector(135, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o567", { "bottomCenter" : vector(135, -65, -1) * millimeter, "topCenter" : vector(135, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o568", { "bottomCenter" : vector(135, -55, -1) * millimeter, "topCenter" : vector(135, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o569", { "bottomCenter" : vector(135, -45, -1) * millimeter, "topCenter" : vector(135, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o570", { "bottomCenter" : vector(135, -35, -1) * millimeter, "topCenter" : vector(135, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o571", { "bottomCenter" : vector(135, -25, -1) * millimeter, "topCenter" : vector(135, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o572", { "bottomCenter" : vector(135, -15, -1) * millimeter, "topCenter" : vector(135, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o573", { "bottomCenter" : vector(135, -5, -1) * millimeter, "topCenter" : vector(135, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o574", { "bottomCenter" : vector(135, 5, -1) * millimeter, "topCenter" : vector(135, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o575", { "bottomCenter" : vector(135, 15, -1) * millimeter, "topCenter" : vector(135, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o576", { "bottomCenter" : vector(135, 25, -1) * millimeter, "topCenter" : vector(135, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o577", { "bottomCenter" : vector(135, 35, -1) * millimeter, "topCenter" : vector(135, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o578", { "bottomCenter" : vector(135, 45, -1) * millimeter, "topCenter" : vector(135, 45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o579", { "bottomCenter" : vector(145, -135, -1) * millimeter, "topCenter" : vector(145, -135, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o580", { "bottomCenter" : vector(145, -125, -1) * millimeter, "topCenter" : vector(145, -125, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o581", { "bottomCenter" : vector(145, -115, -1) * millimeter, "topCenter" : vector(145, -115, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o582", { "bottomCenter" : vector(145, -105, -1) * millimeter, "topCenter" : vector(145, -105, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o583", { "bottomCenter" : vector(145, -95, -1) * millimeter, "topCenter" : vector(145, -95, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o584", { "bottomCenter" : vector(145, -85, -1) * millimeter, "topCenter" : vector(145, -85, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o585", { "bottomCenter" : vector(145, -75, -1) * millimeter, "topCenter" : vector(145, -75, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o586", { "bottomCenter" : vector(145, -65, -1) * millimeter, "topCenter" : vector(145, -65, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o587", { "bottomCenter" : vector(145, -55, -1) * millimeter, "topCenter" : vector(145, -55, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o588", { "bottomCenter" : vector(145, -45, -1) * millimeter, "topCenter" : vector(145, -45, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o589", { "bottomCenter" : vector(145, -35, -1) * millimeter, "topCenter" : vector(145, -35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o590", { "bottomCenter" : vector(145, -25, -1) * millimeter, "topCenter" : vector(145, -25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o591", { "bottomCenter" : vector(145, -15, -1) * millimeter, "topCenter" : vector(145, -15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o592", { "bottomCenter" : vector(145, -5, -1) * millimeter, "topCenter" : vector(145, -5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o593", { "bottomCenter" : vector(145, 5, -1) * millimeter, "topCenter" : vector(145, 5, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o594", { "bottomCenter" : vector(145, 15, -1) * millimeter, "topCenter" : vector(145, 15, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o595", { "bottomCenter" : vector(145, 25, -1) * millimeter, "topCenter" : vector(145, 25, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o596", { "bottomCenter" : vector(145, 35, -1) * millimeter, "topCenter" : vector(145, 35, 3.4) * millimeter, "radius" : 1.7 * millimeter });
    pgOp(context, C5 + "o597", vector(0, 61.8, 0) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-86.5, 60], [-86.558, 60.585], [-86.728, 61.148], [-87.006, 61.667], [-87.379, 62.121], [-87.833, 62.494], [-88.352, 62.772], [-88.915, 62.942], [-89.5, 63], [-113.5, 63], [-114.085, 62.942], [-114.648, 62.772], [-115.167, 62.494], [-115.621, 62.121], [-115.994, 61.667], [-116.272, 61.148], [-116.442, 60.585], [-116.5, 60], [-116.5, 36], [-116.442, 35.415], [-116.272, 34.852], [-115.994, 34.333], [-115.621, 33.879], [-115.167, 33.506], [-114.648, 33.228], [-114.085, 33.058], [-113.5, 33], [-89.5, 33], [-88.915, 33.058], [-88.352, 33.228], [-87.833, 33.506], [-87.379, 33.879], [-87.006, 34.333], [-86.728, 34.852], [-86.558, 35.415], [-86.5, 36]], 6.8);
    fCylinder(context, C5 + "o598", { "bottomCenter" : vector(-121.5, 55, 28) * millimeter, "topCenter" : vector(-121.5, 59.4, 28) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o599", { "bottomCenter" : vector(-121.5, 55, 68) * millimeter, "topCenter" : vector(-121.5, 59.4, 68) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o600", { "bottomCenter" : vector(-81.5, 55, 28) * millimeter, "topCenter" : vector(-81.5, 59.4, 28) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o601", { "bottomCenter" : vector(-81.5, 55, 68) * millimeter, "topCenter" : vector(-81.5, 59.4, 68) * millimeter, "radius" : 1.7 * millimeter });
    pgOp(context, C5 + "o602", vector(0, 61.8, 0) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[15, 87], [14.942, 87.585], [14.772, 88.148], [14.494, 88.667], [14.121, 89.121], [13.667, 89.494], [13.148, 89.772], [12.585, 89.942], [12, 90], [-12, 90], [-12.585, 89.942], [-13.148, 89.772], [-13.667, 89.494], [-14.121, 89.121], [-14.494, 88.667], [-14.772, 88.148], [-14.942, 87.585], [-15, 87], [-15, 63], [-14.942, 62.415], [-14.772, 61.852], [-14.494, 61.333], [-14.121, 60.879], [-13.667, 60.506], [-13.148, 60.228], [-12.585, 60.058], [-12, 60], [12, 60], [12.585, 60.058], [13.148, 60.228], [13.667, 60.506], [14.121, 60.879], [14.494, 61.333], [14.772, 61.852], [14.942, 62.415], [15, 63]], 15.8);
    fCylinder(context, C5 + "o603", { "bottomCenter" : vector(-20, 46, 55) * millimeter, "topCenter" : vector(-20, 59.4, 55) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o604", { "bottomCenter" : vector(-20, 46, 95) * millimeter, "topCenter" : vector(-20, 59.4, 95) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o605", { "bottomCenter" : vector(20, 46, 55) * millimeter, "topCenter" : vector(20, 59.4, 55) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o606", { "bottomCenter" : vector(20, 46, 95) * millimeter, "topCenter" : vector(20, 59.4, 95) * millimeter, "radius" : 1.7 * millimeter });
    pgOp(context, C5 + "o607", vector(0, -147.8, 0) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-103, 42], [-103.058, 42.585], [-103.228, 43.148], [-103.506, 43.667], [-103.879, 44.121], [-104.333, 44.494], [-104.852, 44.772], [-105.415, 44.942], [-106, 45], [-130, 45], [-130.585, 44.942], [-131.148, 44.772], [-131.667, 44.494], [-132.121, 44.121], [-132.494, 43.667], [-132.772, 43.148], [-132.942, 42.585], [-133, 42], [-133, 18], [-132.942, 17.415], [-132.772, 16.852], [-132.494, 16.333], [-132.121, 15.879], [-131.667, 15.506], [-131.148, 15.228], [-130.585, 15.058], [-130, 15], [-106, 15], [-105.415, 15.058], [-104.852, 15.228], [-104.333, 15.506], [-103.879, 15.879], [-103.506, 16.333], [-103.228, 16.852], [-103.058, 17.415], [-103, 18]], 6.8);
    fCylinder(context, C5 + "o608", { "bottomCenter" : vector(-138, -154.6, 10) * millimeter, "topCenter" : vector(-138, -150.2, 10) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o609", { "bottomCenter" : vector(-138, -154.6, 50) * millimeter, "topCenter" : vector(-138, -150.2, 50) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o610", { "bottomCenter" : vector(-98, -154.6, 10) * millimeter, "topCenter" : vector(-98, -150.2, 10) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o611", { "bottomCenter" : vector(-98, -154.6, 50) * millimeter, "topCenter" : vector(-98, -150.2, 50) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o612", { "bottomCenter" : vector(-101.5, 55, 14) * millimeter, "topCenter" : vector(-101.5, 59.4, 14) * millimeter, "radius" : 4.1 * millimeter });
    fCylinder(context, C5 + "o613", { "bottomCenter" : vector(-49.75, -154.6, 32.5) * millimeter, "topCenter" : vector(-49.75, -150.2, 32.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o614", { "bottomCenter" : vector(-19.75, -154.6, 12.5) * millimeter, "topCenter" : vector(-19.75, -150.2, 12.5) * millimeter, "radius" : 1.7 * millimeter });
    fCuboid(context, C5 + "o615", { "corner1" : vector(-171, -163.6, -10) * millimeter, "corner2" : vector(0, 68.4, 138.6) * millimeter });
    fCylinder(context, C5 + "o616", { "bottomCenter" : vector(4.5, -140, -1) * millimeter, "topCenter" : vector(4.5, -140, 5.8) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o617", { "bottomCenter" : vector(4.5, -100, -1) * millimeter, "topCenter" : vector(4.5, -100, 5.8) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o618", { "bottomCenter" : vector(4.5, -60, -1) * millimeter, "topCenter" : vector(4.5, -60, 5.8) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o619", { "bottomCenter" : vector(4.5, -20, -1) * millimeter, "topCenter" : vector(4.5, -20, 5.8) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o620", { "bottomCenter" : vector(4.5, 20, -1) * millimeter, "topCenter" : vector(4.5, 20, 5.8) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o621", { "bottomCenter" : vector(4.5, -154.6, 20) * millimeter, "topCenter" : vector(4.5, -147.8, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o622", { "bottomCenter" : vector(4.5, -154.6, 60) * millimeter, "topCenter" : vector(4.5, -147.8, 60) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o623", { "bottomCenter" : vector(4.5, -154.6, 95) * millimeter, "topCenter" : vector(4.5, -147.8, 95) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o624", { "bottomCenter" : vector(4.5, 52.6, 20) * millimeter, "topCenter" : vector(4.5, 59.4, 20) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o625", { "bottomCenter" : vector(4.5, 52.6, 45) * millimeter, "topCenter" : vector(4.5, 59.4, 45) * millimeter, "radius" : 1.7 * millimeter });
    pgOp(context, C5 + "o626", vector(0, 61.8, 0) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[15, 87], [14.942, 87.585], [14.772, 88.148], [14.494, 88.667], [14.121, 89.121], [13.667, 89.494], [13.148, 89.772], [12.585, 89.942], [12, 90], [-12, 90], [-12.585, 89.942], [-13.148, 89.772], [-13.667, 89.494], [-14.121, 89.121], [-14.494, 88.667], [-14.772, 88.148], [-14.942, 87.585], [-15, 87], [-15, 63], [-14.942, 62.415], [-14.772, 61.852], [-14.494, 61.333], [-14.121, 60.879], [-13.667, 60.506], [-13.148, 60.228], [-12.585, 60.058], [-12, 60], [12, 60], [12.585, 60.058], [13.148, 60.228], [13.667, 60.506], [14.121, 60.879], [14.494, 61.333], [14.772, 61.852], [14.942, 62.415], [15, 63]], 9.2);
    fCylinder(context, C5 + "o627", { "bottomCenter" : vector(-20, 52.6, 55) * millimeter, "topCenter" : vector(-20, 59.4, 55) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o628", { "bottomCenter" : vector(-20, 52.6, 95) * millimeter, "topCenter" : vector(-20, 59.4, 95) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o629", { "bottomCenter" : vector(20, 52.6, 55) * millimeter, "topCenter" : vector(20, 59.4, 55) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C5 + "o630", { "bottomCenter" : vector(20, 52.6, 95) * millimeter, "topCenter" : vector(20, 59.4, 95) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 5";
    cutAll(context, id + "p2WanneR_x5", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]), qCreatedBy(C5, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]), "Wanne rechts (Druck 2 von 2)", color(0.87, 0.81, 0.69));
}

function p2_p2RahmenL(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2RahmenL_a0";
    pgOp(context, A0 + "s0", vector(0, 0, 128.6) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[151, 50.4], [150.846, 51.961], [150.391, 53.461], [149.652, 54.845], [148.657, 56.057], [147.445, 57.052], [146.061, 57.791], [144.561, 58.246], [143, 58.4], [-143, 58.4], [-144.561, 58.246], [-146.061, 57.791], [-147.445, 57.052], [-148.657, 56.057], [-149.652, 54.845], [-150.391, 53.461], [-150.846, 51.961], [-151, 50.4], [-151, -145.6], [-150.846, -147.161], [-150.391, -148.661], [-149.652, -150.045], [-148.657, -151.257], [-147.445, -152.252], [-146.061, -152.991], [-144.561, -153.446], [-143, -153.6], [143, -153.6], [144.561, -153.446], [146.061, -152.991], [147.445, -152.252], [148.657, -151.257], [149.652, -150.045], [150.391, -148.661], [150.846, -147.161], [151, -145.6]], 2.4);
    pgOp(context, A0 + "s1", vector(0, 0, 124.6) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[148.2, 50.4], [148.1, 51.414], [147.804, 52.39], [147.324, 53.289], [146.677, 54.077], [145.889, 54.724], [144.99, 55.204], [144.014, 55.5], [143, 55.6], [-143, 55.6], [-144.014, 55.5], [-144.99, 55.204], [-145.889, 54.724], [-146.677, 54.077], [-147.324, 53.289], [-147.804, 52.39], [-148.1, 51.414], [-148.2, 50.4], [-148.2, -145.6], [-148.1, -146.614], [-147.804, -147.59], [-147.324, -148.489], [-146.677, -149.277], [-145.889, -149.924], [-144.99, -150.404], [-144.014, -150.7], [-143, -150.8], [143, -150.8], [144.014, -150.7], [144.99, -150.404], [145.889, -149.924], [146.677, -149.277], [147.324, -148.489], [147.804, -147.59], [148.1, -146.614], [148.2, -145.6]], 4.01);
    fCuboid(context, A0 + "s2", { "corner1" : vector(-136.6, -150.8, 107.65) * millimeter, "corner2" : vector(52.2, -8, 109.65) * millimeter });
    fCuboid(context, A0 + "s3", { "corner1" : vector(-136.6, -150.8, 107.65) * millimeter, "corner2" : vector(-134.6, -8, 128.61) * millimeter });
    fCuboid(context, A0 + "s4", { "corner1" : vector(50.2, -150.8, 107.65) * millimeter, "corner2" : vector(52.2, -8, 128.61) * millimeter });
    fCuboid(context, A0 + "s5", { "corner1" : vector(-136.6, -10, 107.65) * millimeter, "corner2" : vector(52.2, -8, 128.61) * millimeter });
    fCuboid(context, A0 + "s6", { "corner1" : vector(-113.4, -150.8, 106) * millimeter, "corner2" : vector(-81.4, -142.6, 114.5) * millimeter });
    fCuboid(context, A0 + "s7", { "corner1" : vector(-13.4, -150.8, 106) * millimeter, "corner2" : vector(18.6, -142.6, 114.5) * millimeter });
    fCuboid(context, A0 + "s8", { "corner1" : vector(-79.4, -14.6, 125) * millimeter, "corner2" : vector(-55.4, -9.99, 128) * millimeter });
    fCuboid(context, A0 + "s9", { "corner1" : vector(-39.4, -14.6, 125) * millimeter, "corner2" : vector(-15.4, -9.99, 128) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2RahmenL_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2RahmenL_c1";
    pgOp(context, C1 + "o0", vector(0, 0, 123.6) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[146.2, 52.6], [146.181, 52.795], [146.124, 52.983], [146.031, 53.156], [145.907, 53.307], [145.756, 53.431], [145.583, 53.524], [145.395, 53.581], [145.2, 53.6], [-145.2, 53.6], [-145.395, 53.581], [-145.583, 53.524], [-145.756, 53.431], [-145.907, 53.307], [-146.031, 53.156], [-146.124, 52.983], [-146.181, 52.795], [-146.2, 52.6], [-146.2, -147.8], [-146.181, -147.995], [-146.124, -148.183], [-146.031, -148.356], [-145.907, -148.507], [-145.756, -148.631], [-145.583, -148.724], [-145.395, -148.781], [-145.2, -148.8], [145.2, -148.8], [145.395, -148.781], [145.583, -148.724], [145.756, -148.631], [145.907, -148.507], [146.031, -148.356], [146.124, -148.183], [146.181, -147.995], [146.2, -147.8]], 5);
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(-144.6, -147.2, 123.6) * millimeter, "topCenter" : vector(-144.6, -147.2, 128.6) * millimeter, "radius" : 7.1 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(-144.6, 52, 123.6) * millimeter, "topCenter" : vector(-144.6, 52, 128.6) * millimeter, "radius" : 7.1 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(144.6, -147.2, 123.6) * millimeter, "topCenter" : vector(144.6, -147.2, 128.6) * millimeter, "radius" : 7.1 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(144.6, 52, 123.6) * millimeter, "topCenter" : vector(144.6, 52, 128.6) * millimeter, "radius" : 7.1 * millimeter });
    pgOp(context, C1 + "o5", vector(0, 0, 128.1) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[50.2, -13], [50.142, -12.415], [49.972, -11.852], [49.694, -11.333], [49.321, -10.879], [48.867, -10.506], [48.348, -10.228], [47.785, -10.058], [47.2, -10], [-131.6, -10], [-132.185, -10.058], [-132.748, -10.228], [-133.267, -10.506], [-133.721, -10.879], [-134.094, -11.333], [-134.372, -11.852], [-134.542, -12.415], [-134.6, -13], [-134.6, -147.4], [-134.542, -147.985], [-134.372, -148.548], [-134.094, -149.067], [-133.721, -149.521], [-133.267, -149.894], [-132.748, -150.172], [-132.185, -150.342], [-131.6, -150.4], [47.2, -150.4], [47.785, -150.342], [48.348, -150.172], [48.867, -149.894], [49.321, -149.521], [49.694, -149.067], [49.972, -148.548], [50.142, -147.985], [50.2, -147.4]], 3.9);
    fCuboid(context, C1 + "o6", { "corner1" : vector(-134.6, -152.6, 123.6) * millimeter, "corner2" : vector(50.2, -141.6, 128.61) * millimeter });
    fCuboid(context, C1 + "o7", { "corner1" : vector(-67.4, -11, 129.5) * millimeter, "corner2" : vector(-27.4, -1, 132) * millimeter });
    fCuboid(context, C1 + "o8", { "corner1" : vector(22.6, -149.8, 106.65) * millimeter, "corner2" : vector(49.2, -127.6, 110.65) * millimeter });
    fCuboid(context, C1 + "o9", { "corner1" : vector(-112.9, -142.9, 106.65) * millimeter, "corner2" : vector(-81.9, -140.3, 110.65) * millimeter });
    fCuboid(context, C1 + "o10", { "corner1" : vector(-12.9, -142.9, 106.65) * millimeter, "corner2" : vector(18.1, -140.3, 110.65) * millimeter });
    fCylinder(context, C1 + "o11", { "bottomCenter" : vector(-144.6, -147.2, 127.6) * millimeter, "topCenter" : vector(-144.6, -147.2, 132) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o12", { "bottomCenter" : vector(-144.6, 52, 127.6) * millimeter, "topCenter" : vector(-144.6, 52, 132) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o13", { "bottomCenter" : vector(144.6, -147.2, 127.6) * millimeter, "topCenter" : vector(144.6, -147.2, 132) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o14", { "bottomCenter" : vector(144.6, 52, 127.6) * millimeter, "topCenter" : vector(144.6, 52, 132) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o15", { "bottomCenter" : vector(-105.4, -151.8, 113.5) * millimeter, "topCenter" : vector(-105.4, -141.6, 113.5) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o16", { "bottomCenter" : vector(-89.4, -151.8, 113.5) * millimeter, "topCenter" : vector(-89.4, -141.6, 113.5) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o17", { "bottomCenter" : vector(-5.4, -151.8, 113.5) * millimeter, "topCenter" : vector(-5.4, -141.6, 113.5) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o18", { "bottomCenter" : vector(10.6, -151.8, 113.5) * millimeter, "topCenter" : vector(10.6, -141.6, 113.5) * millimeter, "radius" : 1.3 * millimeter });
    fCuboid(context, C1 + "o19", { "corner1" : vector(60, -163.6, 88.6) * millimeter, "corner2" : vector(171, 68.4, 141) * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2RahmenL_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "p2RahmenL_a2";
    fCuboid(context, A2 + "s0", { "corner1" : vector(57, -150.6, 125.6) * millimeter, "corner2" : vector(72, 55.4, 128.6) * millimeter });
    fCuboid(context, A2 + "s1", { "corner1" : vector(57, -150.6, 128.59) * millimeter, "corner2" : vector(60, 55.4, 129.6) * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "p2RahmenL_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 3";
    const C3 = id + "p2RahmenL_c3";
    fCylinder(context, C3 + "o0", { "bottomCenter" : vector(66, -120, 125.1) * millimeter, "topCenter" : vector(66, -120, 128.61) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C3 + "o1", { "bottomCenter" : vector(66, -50, 125.1) * millimeter, "topCenter" : vector(66, -50, 128.61) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C3 + "o2", { "bottomCenter" : vector(66, 20, 125.1) * millimeter, "topCenter" : vector(66, 20, 128.61) * millimeter, "radius" : 1.3 * millimeter });
    prog[] = "Abziehen Stufe 3";
    cutAll(context, id + "p2RahmenL_x3", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), qCreatedBy(C3, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), "Deckel-Rahmen links mit Mulde (Display-Klappe, Druck 1 von 2)", color(0.87, 0.81, 0.69));
}

function p2_p2RahmenR(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2RahmenR_a0";
    pgOp(context, A0 + "s0", vector(0, 0, 128.6) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[151, 50.4], [150.846, 51.961], [150.391, 53.461], [149.652, 54.845], [148.657, 56.057], [147.445, 57.052], [146.061, 57.791], [144.561, 58.246], [143, 58.4], [-143, 58.4], [-144.561, 58.246], [-146.061, 57.791], [-147.445, 57.052], [-148.657, 56.057], [-149.652, 54.845], [-150.391, 53.461], [-150.846, 51.961], [-151, 50.4], [-151, -145.6], [-150.846, -147.161], [-150.391, -148.661], [-149.652, -150.045], [-148.657, -151.257], [-147.445, -152.252], [-146.061, -152.991], [-144.561, -153.446], [-143, -153.6], [143, -153.6], [144.561, -153.446], [146.061, -152.991], [147.445, -152.252], [148.657, -151.257], [149.652, -150.045], [150.391, -148.661], [150.846, -147.161], [151, -145.6]], 2.4);
    pgOp(context, A0 + "s1", vector(0, 0, 124.6) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[148.2, 50.4], [148.1, 51.414], [147.804, 52.39], [147.324, 53.289], [146.677, 54.077], [145.889, 54.724], [144.99, 55.204], [144.014, 55.5], [143, 55.6], [-143, 55.6], [-144.014, 55.5], [-144.99, 55.204], [-145.889, 54.724], [-146.677, 54.077], [-147.324, 53.289], [-147.804, 52.39], [-148.1, 51.414], [-148.2, 50.4], [-148.2, -145.6], [-148.1, -146.614], [-147.804, -147.59], [-147.324, -148.489], [-146.677, -149.277], [-145.889, -149.924], [-144.99, -150.404], [-144.014, -150.7], [-143, -150.8], [143, -150.8], [144.014, -150.7], [144.99, -150.404], [145.889, -149.924], [146.677, -149.277], [147.324, -148.489], [147.804, -147.59], [148.1, -146.614], [148.2, -145.6]], 4.01);
    fCuboid(context, A0 + "s2", { "corner1" : vector(-136.6, -150.8, 107.65) * millimeter, "corner2" : vector(52.2, -8, 109.65) * millimeter });
    fCuboid(context, A0 + "s3", { "corner1" : vector(-136.6, -150.8, 107.65) * millimeter, "corner2" : vector(-134.6, -8, 128.61) * millimeter });
    fCuboid(context, A0 + "s4", { "corner1" : vector(50.2, -150.8, 107.65) * millimeter, "corner2" : vector(52.2, -8, 128.61) * millimeter });
    fCuboid(context, A0 + "s5", { "corner1" : vector(-136.6, -10, 107.65) * millimeter, "corner2" : vector(52.2, -8, 128.61) * millimeter });
    fCuboid(context, A0 + "s6", { "corner1" : vector(-113.4, -150.8, 106) * millimeter, "corner2" : vector(-81.4, -142.6, 114.5) * millimeter });
    fCuboid(context, A0 + "s7", { "corner1" : vector(-13.4, -150.8, 106) * millimeter, "corner2" : vector(18.6, -142.6, 114.5) * millimeter });
    fCuboid(context, A0 + "s8", { "corner1" : vector(-79.4, -14.6, 125) * millimeter, "corner2" : vector(-55.4, -9.99, 128) * millimeter });
    fCuboid(context, A0 + "s9", { "corner1" : vector(-39.4, -14.6, 125) * millimeter, "corner2" : vector(-15.4, -9.99, 128) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2RahmenR_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2RahmenR_c1";
    pgOp(context, C1 + "o0", vector(0, 0, 123.6) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[146.2, 52.6], [146.181, 52.795], [146.124, 52.983], [146.031, 53.156], [145.907, 53.307], [145.756, 53.431], [145.583, 53.524], [145.395, 53.581], [145.2, 53.6], [-145.2, 53.6], [-145.395, 53.581], [-145.583, 53.524], [-145.756, 53.431], [-145.907, 53.307], [-146.031, 53.156], [-146.124, 52.983], [-146.181, 52.795], [-146.2, 52.6], [-146.2, -147.8], [-146.181, -147.995], [-146.124, -148.183], [-146.031, -148.356], [-145.907, -148.507], [-145.756, -148.631], [-145.583, -148.724], [-145.395, -148.781], [-145.2, -148.8], [145.2, -148.8], [145.395, -148.781], [145.583, -148.724], [145.756, -148.631], [145.907, -148.507], [146.031, -148.356], [146.124, -148.183], [146.181, -147.995], [146.2, -147.8]], 5);
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(-144.6, -147.2, 123.6) * millimeter, "topCenter" : vector(-144.6, -147.2, 128.6) * millimeter, "radius" : 7.1 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(-144.6, 52, 123.6) * millimeter, "topCenter" : vector(-144.6, 52, 128.6) * millimeter, "radius" : 7.1 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(144.6, -147.2, 123.6) * millimeter, "topCenter" : vector(144.6, -147.2, 128.6) * millimeter, "radius" : 7.1 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(144.6, 52, 123.6) * millimeter, "topCenter" : vector(144.6, 52, 128.6) * millimeter, "radius" : 7.1 * millimeter });
    pgOp(context, C1 + "o5", vector(0, 0, 128.1) * millimeter, vector(1, 0, 0), vector(0, 1, 0), [[50.2, -13], [50.142, -12.415], [49.972, -11.852], [49.694, -11.333], [49.321, -10.879], [48.867, -10.506], [48.348, -10.228], [47.785, -10.058], [47.2, -10], [-131.6, -10], [-132.185, -10.058], [-132.748, -10.228], [-133.267, -10.506], [-133.721, -10.879], [-134.094, -11.333], [-134.372, -11.852], [-134.542, -12.415], [-134.6, -13], [-134.6, -147.4], [-134.542, -147.985], [-134.372, -148.548], [-134.094, -149.067], [-133.721, -149.521], [-133.267, -149.894], [-132.748, -150.172], [-132.185, -150.342], [-131.6, -150.4], [47.2, -150.4], [47.785, -150.342], [48.348, -150.172], [48.867, -149.894], [49.321, -149.521], [49.694, -149.067], [49.972, -148.548], [50.142, -147.985], [50.2, -147.4]], 3.9);
    fCuboid(context, C1 + "o6", { "corner1" : vector(-134.6, -152.6, 123.6) * millimeter, "corner2" : vector(50.2, -141.6, 128.61) * millimeter });
    fCuboid(context, C1 + "o7", { "corner1" : vector(-67.4, -11, 129.5) * millimeter, "corner2" : vector(-27.4, -1, 132) * millimeter });
    fCuboid(context, C1 + "o8", { "corner1" : vector(22.6, -149.8, 106.65) * millimeter, "corner2" : vector(49.2, -127.6, 110.65) * millimeter });
    fCuboid(context, C1 + "o9", { "corner1" : vector(-112.9, -142.9, 106.65) * millimeter, "corner2" : vector(-81.9, -140.3, 110.65) * millimeter });
    fCuboid(context, C1 + "o10", { "corner1" : vector(-12.9, -142.9, 106.65) * millimeter, "corner2" : vector(18.1, -140.3, 110.65) * millimeter });
    fCylinder(context, C1 + "o11", { "bottomCenter" : vector(-144.6, -147.2, 127.6) * millimeter, "topCenter" : vector(-144.6, -147.2, 132) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o12", { "bottomCenter" : vector(-144.6, 52, 127.6) * millimeter, "topCenter" : vector(-144.6, 52, 132) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o13", { "bottomCenter" : vector(144.6, -147.2, 127.6) * millimeter, "topCenter" : vector(144.6, -147.2, 132) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o14", { "bottomCenter" : vector(144.6, 52, 127.6) * millimeter, "topCenter" : vector(144.6, 52, 132) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o15", { "bottomCenter" : vector(-105.4, -151.8, 113.5) * millimeter, "topCenter" : vector(-105.4, -141.6, 113.5) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o16", { "bottomCenter" : vector(-89.4, -151.8, 113.5) * millimeter, "topCenter" : vector(-89.4, -141.6, 113.5) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o17", { "bottomCenter" : vector(-5.4, -151.8, 113.5) * millimeter, "topCenter" : vector(-5.4, -141.6, 113.5) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o18", { "bottomCenter" : vector(10.6, -151.8, 113.5) * millimeter, "topCenter" : vector(10.6, -141.6, 113.5) * millimeter, "radius" : 1.3 * millimeter });
    fCuboid(context, C1 + "o19", { "corner1" : vector(-171, -163.6, 88.6) * millimeter, "corner2" : vector(60, 68.4, 141) * millimeter });
    fCuboid(context, C1 + "o20", { "corner1" : vector(59, -154.6, 123.6) * millimeter, "corner2" : vector(72.3, 59.4, 128.6) * millimeter });
    fCylinder(context, C1 + "o21", { "bottomCenter" : vector(66, -120, 127.6) * millimeter, "topCenter" : vector(66, -120, 132) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o22", { "bottomCenter" : vector(66, -50, 127.6) * millimeter, "topCenter" : vector(66, -50, 132) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o23", { "bottomCenter" : vector(66, 20, 127.6) * millimeter, "topCenter" : vector(66, 20, 132) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2RahmenR_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Deckel-Rahmen rechts (Druck 2 von 2)", color(0.87, 0.81, 0.69));
}

function p2_p2KlappeAuf(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2KlappeAuf_a0";
    pgOp(context, A0 + "s0", vector(0, -146.6, 264.6) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[49.6, -13.6], [49.542, -13.015], [49.372, -12.452], [49.094, -11.933], [48.721, -11.479], [48.267, -11.106], [47.748, -10.828], [47.185, -10.658], [46.6, -10.6], [-131, -10.6], [-131.585, -10.658], [-132.148, -10.828], [-132.667, -11.106], [-133.121, -11.479], [-133.494, -11.933], [-133.772, -12.452], [-133.942, -13.015], [-134, -13.6], [-134, -138.6], [-133.942, -139.185], [-133.772, -139.748], [-133.494, -140.267], [-133.121, -140.721], [-132.667, -141.094], [-132.148, -141.372], [-131.585, -141.542], [-131, -141.6], [46.6, -141.6], [47.185, -141.542], [47.748, -141.372], [48.267, -141.094], [48.721, -140.721], [49.094, -140.267], [49.372, -139.748], [49.542, -139.185], [49.6, -138.6]], 3);
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-131, -141.6, 123) * millimeter, "topCenter" : vector(46.6, -141.6, 123) * millimeter, "radius" : 8 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2KlappeAuf_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2KlappeAuf_c1";
    fCuboid(context, C1 + "o0", { "corner1" : vector(-135, -146.6, 114) * millimeter, "corner2" : vector(50.6, -132.6, 132) * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2KlappeAuf_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "p2KlappeAuf_a2";
    fCuboid(context, A2 + "s0", { "corner1" : vector(-118.8, -146.61, 241.9) * millimeter, "corner2" : vector(24, -142.1, 243.1) * millimeter });
    fCuboid(context, A2 + "s1", { "corner1" : vector(-118.8, -146.61, 139.9) * millimeter, "corner2" : vector(24, -142.1, 141.1) * millimeter });
    fCuboid(context, A2 + "s2", { "corner1" : vector(-132, -146.61, 153.1) * millimeter, "corner2" : vector(-130.8, -142.1, 229.9) * millimeter });
    fCuboid(context, A2 + "s3", { "corner1" : vector(36, -146.61, 153.1) * millimeter, "corner2" : vector(37.2, -142.1, 229.9) * millimeter });
    fCylinder(context, A2 + "s4", { "bottomCenter" : vector(-125.85, -140.6, 134.02) * millimeter, "topCenter" : vector(-125.85, -146.61, 134.02) * millimeter, "radius" : 3.5 * millimeter });
    fCylinder(context, A2 + "s5", { "bottomCenter" : vector(-125.85, -140.6, 248.98) * millimeter, "topCenter" : vector(-125.85, -146.61, 248.98) * millimeter, "radius" : 3.5 * millimeter });
    fCylinder(context, A2 + "s6", { "bottomCenter" : vector(31.05, -140.6, 134.02) * millimeter, "topCenter" : vector(31.05, -146.61, 134.02) * millimeter, "radius" : 3.5 * millimeter });
    fCylinder(context, A2 + "s7", { "bottomCenter" : vector(31.05, -140.6, 248.98) * millimeter, "topCenter" : vector(31.05, -146.61, 248.98) * millimeter, "radius" : 3.5 * millimeter });
    fCuboid(context, A2 + "s8", { "corner1" : vector(-112.4, -146.61, 128.5) * millimeter, "corner2" : vector(-82.4, -142.6, 139) * millimeter });
    fCuboid(context, A2 + "s9", { "corner1" : vector(-12.4, -146.61, 128.5) * millimeter, "corner2" : vector(17.6, -142.6, 139) * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "p2KlappeAuf_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 3";
    const C3 = id + "p2KlappeAuf_c3";
    pgOp(context, C3 + "o0", vector(0, -145.6, 264.6) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[30.705, -30.14], [30.686, -29.945], [30.629, -29.757], [30.536, -29.584], [30.412, -29.433], [30.261, -29.309], [30.088, -29.216], [29.9, -29.159], [29.705, -29.14], [-124.505, -29.14], [-124.7, -29.159], [-124.888, -29.216], [-125.061, -29.309], [-125.212, -29.433], [-125.336, -29.584], [-125.429, -29.757], [-125.486, -29.945], [-125.505, -30.14], [-125.505, -116.06], [-125.486, -116.255], [-125.429, -116.443], [-125.336, -116.616], [-125.212, -116.767], [-125.061, -116.891], [-124.888, -116.984], [-124.7, -117.041], [-124.505, -117.06], [29.705, -117.06], [29.9, -117.041], [30.088, -116.984], [30.261, -116.891], [30.412, -116.767], [30.536, -116.616], [30.629, -116.443], [30.686, -116.255], [30.705, -116.06]], 5);
    fCylinder(context, C3 + "o1", { "bottomCenter" : vector(-125.85, -139.6, 134.02) * millimeter, "topCenter" : vector(-125.85, -148.8, 134.02) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C3 + "o2", { "bottomCenter" : vector(-125.85, -139.6, 248.98) * millimeter, "topCenter" : vector(-125.85, -148.8, 248.98) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C3 + "o3", { "bottomCenter" : vector(31.05, -139.6, 134.02) * millimeter, "topCenter" : vector(31.05, -148.8, 134.02) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C3 + "o4", { "bottomCenter" : vector(31.05, -139.6, 248.98) * millimeter, "topCenter" : vector(31.05, -148.8, 248.98) * millimeter, "radius" : 1.1 * millimeter });
    fCylinder(context, C3 + "o5", { "bottomCenter" : vector(-105.4, -141.6, 134.5) * millimeter, "topCenter" : vector(-105.4, -146, 134.5) * millimeter, "radius" : 2 * millimeter });
    fCylinder(context, C3 + "o6", { "bottomCenter" : vector(-89.4, -141.6, 134.5) * millimeter, "topCenter" : vector(-89.4, -146, 134.5) * millimeter, "radius" : 2 * millimeter });
    fCylinder(context, C3 + "o7", { "bottomCenter" : vector(-5.4, -141.6, 134.5) * millimeter, "topCenter" : vector(-5.4, -146, 134.5) * millimeter, "radius" : 2 * millimeter });
    fCylinder(context, C3 + "o8", { "bottomCenter" : vector(10.6, -141.6, 134.5) * millimeter, "topCenter" : vector(10.6, -146, 134.5) * millimeter, "radius" : 2 * millimeter });
    prog[] = "Abziehen Stufe 3";
    cutAll(context, id + "p2KlappeAuf_x3", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), qCreatedBy(C3, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), "Display-Klappe (Druckteil, Waveshare 7HP-CAPQLED) (offen 90°)", color(0.93, 0.9, 0.84));
}

function p2_p2Scharnier1Auf(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2Scharnier1Auf_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-112.4, -141.6, 123) * millimeter, "topCenter" : vector(-82.4, -141.6, 123) * millimeter, "radius" : 5 * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(-112.4, -141.6, 122) * millimeter, "corner2" : vector(-82.4, -126.6, 124) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(-112.4, -142.6, 123) * millimeter, "corner2" : vector(-82.4, -140.6, 138) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2Scharnier1Auf_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Reibscharnier 1 (Platzhalter, Konstantmoment, gekauft) (offen 90°)", color(0.55, 0.57, 0.6));
}

function p2_p2Scharnier2Auf(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2Scharnier2Auf_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-12.4, -141.6, 123) * millimeter, "topCenter" : vector(17.6, -141.6, 123) * millimeter, "radius" : 5 * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(-12.4, -141.6, 122) * millimeter, "corner2" : vector(17.6, -126.6, 124) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(-12.4, -142.6, 123) * millimeter, "corner2" : vector(17.6, -140.6, 138) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2Scharnier2Auf_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Reibscharnier 2 (Platzhalter, Konstantmoment, gekauft) (offen 90°)", color(0.55, 0.57, 0.6));
}

function p2_p2DisplayAuf(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2DisplayAuf_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-130.4, -146.6, 141.5) * millimeter, "corner2" : vector(35.6, -140.6, 241.5) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(-129.85, -140.61, 138) * millimeter, "corner2" : vector(35.05, -139, 245) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(-123.85, -139.01, 142) * millimeter, "corner2" : vector(31.05, -132, 241) * millimeter });
    fCuboid(context, A0 + "s3", { "corner1" : vector(-132.85, -139.01, 161.5) * millimeter, "corner2" : vector(-129.84, -135, 221.5) * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(-125.85, -139, 134.02) * millimeter, "topCenter" : vector(-125.85, -140.6, 134.02) * millimeter, "radius" : 3.5 * millimeter });
    fCuboid(context, A0 + "s5", { "corner1" : vector(-129.35, -140.6, 134.02) * millimeter, "corner2" : vector(-122.35, -139, 139) * millimeter });
    fCylinder(context, A0 + "s6", { "bottomCenter" : vector(-125.85, -139, 248.98) * millimeter, "topCenter" : vector(-125.85, -140.6, 248.98) * millimeter, "radius" : 3.5 * millimeter });
    fCuboid(context, A0 + "s7", { "corner1" : vector(-129.35, -140.6, 244) * millimeter, "corner2" : vector(-122.35, -139, 248.98) * millimeter });
    fCylinder(context, A0 + "s8", { "bottomCenter" : vector(31.05, -139, 134.02) * millimeter, "topCenter" : vector(31.05, -140.6, 134.02) * millimeter, "radius" : 3.5 * millimeter });
    fCuboid(context, A0 + "s9", { "corner1" : vector(27.55, -140.6, 134.02) * millimeter, "corner2" : vector(34.55, -139, 139) * millimeter });
    fCylinder(context, A0 + "s10", { "bottomCenter" : vector(31.05, -139, 248.98) * millimeter, "topCenter" : vector(31.05, -140.6, 248.98) * millimeter, "radius" : 3.5 * millimeter });
    fCuboid(context, A0 + "s11", { "corner1" : vector(27.55, -140.6, 244) * millimeter, "corner2" : vector(34.55, -139, 248.98) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2DisplayAuf_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2DisplayAuf_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-125.85, -138, 134.02) * millimeter, "topCenter" : vector(-125.85, -141.6, 134.02) * millimeter, "radius" : 1.6 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(-125.85, -138, 248.98) * millimeter, "topCenter" : vector(-125.85, -141.6, 248.98) * millimeter, "radius" : 1.6 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(31.05, -138, 134.02) * millimeter, "topCenter" : vector(31.05, -141.6, 134.02) * millimeter, "radius" : 1.6 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(31.05, -138, 248.98) * millimeter, "topCenter" : vector(31.05, -141.6, 248.98) * millimeter, "radius" : 1.6 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2DisplayAuf_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Waveshare 7HP-CAPQLED (Dummy, Dicke angenommen) (offen 90°)", color(0.12, 0.12, 0.14));
}

function p2_p2DisplaySteckerAuf(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2DisplaySteckerAuf_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(33.05, -141.75, 217) * millimeter, "corner2" : vector(48.05, -129.75, 239) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(33.05, -139.75, 203.5) * millimeter, "corner2" : vector(45.05, -131.75, 214.5) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(33.05, -139.75, 188.5) * millimeter, "corner2" : vector(45.05, -131.75, 199.5) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2DisplaySteckerAuf_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Display-Stecker HDMI / Touch-USB / Power-USB, 90° gewinkelt nach vorn (offen 90°)", color(0.3, 0.3, 0.3));
}

function p2_p2Wandler5V(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2Wandler5V_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(125.6, -140, 20) * millimeter, "corner2" : vector(146.6, -101, 73) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2Wandler5V_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Step-down 12 V -> 5 V stehend (53 x 39 x 21)", color(0.2, 0.4, 0.2));
}

function p2_p2Buchse12V(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2Buchse12V_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-101.5, 58.4, 14) * millimeter, "topCenter" : vector(-101.5, 60.9, 14) * millimeter, "radius" : 5.5 * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-101.5, 36, 14) * millimeter, "topCenter" : vector(-101.5, 58.41, 14) * millimeter, "radius" : 4 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-101.5, 54, 14) * millimeter, "topCenter" : vector(-101.5, 55.95, 14) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2Buchse12V_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "DC-Buchse 12 V (Bund Ø 11 außen, Körper Ø 8 x 20, Mutter Ø 12; Schätzung)", color(0.15, 0.15, 0.15));
}

function p2_p2Wago1(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2Wago1_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(40, -150.2, 2.4) * millimeter, "corner2" : vector(54, -144.4, 19.1) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2Wago1_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "WAGO 2273 (14 x 5.8 x 16.7)", color(0.9, 0.55, 0.2));
}

function p2_p2Wago2(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2Wago2_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(58, -150.2, 2.4) * millimeter, "corner2" : vector(72, -144.4, 19.1) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2Wago2_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "WAGO 2273 (14 x 5.8 x 16.7)", color(0.9, 0.55, 0.2));
}

function p2_p2Pi(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2Pi_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(123.6, -60, 10) * millimeter, "corner2" : vector(143.6, 25, 80) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2Pi_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Raspberry Pi stehend an der Seitenwand (Dummy 85 x 70 x 20)", color(0.35, 0.62, 0.45));
}

function p2_p2Pico(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2Pico_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-143.6, -60, 10) * millimeter, "corner2" : vector(-131.6, 30, 74) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2Pico_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "BTT SKR Pico stehend an der Seitenwand (Dummy 90 x 64 x 12)", color(0.35, 0.62, 0.45));
}

function p2_p2QVLPlatte(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2QVLPlatte_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-104.5, -26, 20.35) * millimeter, "corner2" : vector(-15.5, -20, 103.65) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(-86, -31, 20.35) * millimeter, "corner2" : vector(-34, -25.99, 23.35) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(-86, -31, 100.65) * millimeter, "corner2" : vector(-34, -25.99, 103.65) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2QVLPlatte_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2QVLPlatte_c1";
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
    cutAll(context, id + "p2QVLPlatte_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV L: QV-Rahmen v2 Bodenplatte (Anschlagleisten, 6 x M3 von hinten in die Ambosse)", color(0.93, 0.55, 0.2));
}

function p2_p2QVLAmbossO(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2QVLAmbossO_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-95.5, -60, 90.5) * millimeter, "corner2" : vector(-24.5, -26, 100.5) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(-95.5, -33.181, 86.5) * millimeter, "corner2" : vector(-85.5, -31.181, 90.51) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(-95.5, -50.819, 86.5) * millimeter, "corner2" : vector(-85.5, -48.819, 90.51) * millimeter });
    fCuboid(context, A0 + "s3", { "corner1" : vector(-34.5, -33.181, 86.5) * millimeter, "corner2" : vector(-24.5, -31.181, 90.51) * millimeter });
    fCuboid(context, A0 + "s4", { "corner1" : vector(-34.5, -50.819, 86.5) * millimeter, "corner2" : vector(-24.5, -48.819, 90.51) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2QVLAmbossO_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2QVLAmbossO_c1";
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
    cutAll(context, id + "p2QVLAmbossO_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV L: QV-Rahmen v2 Amboss oben (10 dick)", color(0.93, 0.55, 0.2));
}

function p2_p2QVLAmbossU(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2QVLAmbossU_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-95.5, -60, 23.5) * millimeter, "corner2" : vector(-24.5, -26, 33.5) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(-95.5, -33.181, 33.49) * millimeter, "corner2" : vector(-85.5, -31.181, 37.5) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(-95.5, -50.819, 33.49) * millimeter, "corner2" : vector(-85.5, -48.819, 37.5) * millimeter });
    fCuboid(context, A0 + "s3", { "corner1" : vector(-34.5, -33.181, 33.49) * millimeter, "corner2" : vector(-24.5, -31.181, 37.5) * millimeter });
    fCuboid(context, A0 + "s4", { "corner1" : vector(-34.5, -50.819, 33.49) * millimeter, "corner2" : vector(-24.5, -48.819, 37.5) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2QVLAmbossU_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2QVLAmbossU_c1";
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
    cutAll(context, id + "p2QVLAmbossU_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV L: QV-Rahmen v2 Amboss unten (gleiches Teil, 180° gedreht)", color(0.93, 0.55, 0.2));
}

function p2_p2QVLSteg(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2QVLSteg_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-95.5, -67.2, 20.35) * millimeter, "corner2" : vector(-24.5, -60, 103.65) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(-86, -60.01, 20.35) * millimeter, "corner2" : vector(-34, -55, 23.35) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(-86, -60.01, 100.65) * millimeter, "corner2" : vector(-34, -55, 103.65) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2QVLSteg_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2QVLSteg_c1";
    fCuboid(context, C1 + "o0", { "corner1" : vector(-84.5, -68.2, 34) * millimeter, "corner2" : vector(-35.5, -59, 90) * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2QVLSteg_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "p2QVLSteg_a2";
    fCuboid(context, A2 + "s0", { "corner1" : vector(-69, -67.2, 33.9) * millimeter, "corner2" : vector(-51, -60, 90.1) * millimeter });
    fCylinder(context, A2 + "s1", { "bottomCenter" : vector(-60, -57, 62) * millimeter, "topCenter" : vector(-60, -67.2, 62) * millimeter, "radius" : 18 * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "p2QVLSteg_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 3";
    const C3 = id + "p2QVLSteg_c3";
    fCylinder(context, C3 + "o0", { "bottomCenter" : vector(-60, -58.2, 62) * millimeter, "topCenter" : vector(-60, -68.2, 62) * millimeter, "radius" : 15.15 * millimeter });
    fCylinder(context, C3 + "o1", { "bottomCenter" : vector(-60, -56, 62) * millimeter, "topCenter" : vector(-60, -58.21, 62) * millimeter, "radius" : 12.25 * millimeter });
    coneOp(context, C3 + "o2", vector(-60, -66.6, 62) * millimeter, vector(-60, -67.21, 62) * millimeter, 15.15, 15.75);
    fCylinder(context, C3 + "o3", { "bottomCenter" : vector(-86, -59, 28.5) * millimeter, "topCenter" : vector(-86, -68.2, 28.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o4", { "bottomCenter" : vector(-86, -59, 95.5) * millimeter, "topCenter" : vector(-86, -68.2, 95.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o5", { "bottomCenter" : vector(-34, -59, 28.5) * millimeter, "topCenter" : vector(-34, -68.2, 28.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o6", { "bottomCenter" : vector(-34, -59, 95.5) * millimeter, "topCenter" : vector(-34, -68.2, 95.5) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 3";
    cutAll(context, id + "p2QVLSteg_x3", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), qCreatedBy(C3, EntityType.BODY));
    prog[] = "Körper Stufe 4";
    const A4 = id + "p2QVLSteg_a4";
    pgOp(context, A4 + "s0", vector(-60, -58.2, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[13.154, 7.017], [13.543, 7.242], [13.043, 8.108], [12.654, 7.883]], 8.2);
    pgOp(context, A4 + "s1", vector(-60, -58.2, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[0.5, 14.9], [0.5, 15.35], [-0.5, 15.35], [-0.5, 14.9]], 8.2);
    pgOp(context, A4 + "s2", vector(-60, -58.2, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-12.654, 7.883], [-13.043, 8.108], [-13.543, 7.242], [-13.154, 7.017]], 8.2);
    pgOp(context, A4 + "s3", vector(-60, -58.2, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-13.154, -7.017], [-13.543, -7.242], [-13.043, -8.108], [-12.654, -7.883]], 8.2);
    pgOp(context, A4 + "s4", vector(-60, -58.2, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-0.5, -14.9], [-0.5, -15.35], [0.5, -15.35], [0.5, -14.9]], 8.2);
    pgOp(context, A4 + "s5", vector(-60, -58.2, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[12.654, -7.883], [13.043, -8.108], [13.543, -7.242], [13.154, -7.017]], 8.2);
    prog[] = "Vereinigen Stufe 4";
    unionAll(context, id + "p2QVLSteg_u4", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]), "QV L: QV-Rahmen v2 Steg vorn mit Gegenlager 6200 (7,2 dick)", color(0.93, 0.55, 0.2));
}

function p2_p2QVLWelle(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2QVLWelle_a0";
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
    unionAll(context, id + "p2QVLWelle_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2QVLWelle_c1";
    fCuboid(context, C1 + "o0", { "corner1" : vector(-51.5, -19.4, 48) * millimeter, "corner2" : vector(-46, -6.5, 76) * millimeter });
    fCuboid(context, C1 + "o1", { "corner1" : vector(-74, -19.4, 48) * millimeter, "corner2" : vector(-68.5, -6.5, 76) * millimeter });
    pgOp(context, C1 + "o2", vector(-60, -28.4, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[6.786, 10.498], [5.623, 11.164], [4.396, 11.701], [3.119, 12.105], [1.805, 12.369], [0.471, 12.491], [-0.869, 12.47], [-2.198, 12.305], [-3.503, 11.999], [-4.767, 11.555], [-5.976, 10.979], [-7.117, 10.276], [-8.176, 9.456], [-9.141, 8.526], [-10.001, 7.499], [-10.746, 6.386], [-11.368, 5.199], [-11.859, 3.952], [-12.214, 2.66], [-12.428, 1.338], [-12.5, 0], [-12.428, -1.338], [-12.214, -2.66], [-11.859, -3.952], [-11.368, -5.199], [-10.746, -6.386], [-10.001, -7.499], [-9.141, -8.526], [-8.176, -9.456], [-7.117, -10.276], [-5.976, -10.979], [-4.767, -11.555], [-3.503, -11.999], [-2.198, -12.305], [-0.869, -12.47], [0.471, -12.491], [1.805, -12.369], [3.119, -12.105], [4.396, -11.701], [5.623, -11.164], [6.786, -10.498], [5.789, -10.759], [4.772, -10.926], [3.744, -10.997], [2.714, -10.972], [1.691, -10.85], [0.684, -10.633], [-0.299, -10.323], [-1.248, -9.922], [-2.156, -9.435], [-3.014, -8.864], [-3.814, -8.216], [-4.551, -7.495], [-5.217, -6.709], [-5.807, -5.864], [-6.315, -4.967], [-6.736, -4.027], [-7.068, -3.052], [-7.307, -2.05], [-7.452, -1.029], [-7.5, 0], [-7.452, 1.029], [-7.307, 2.05], [-7.068, 3.052], [-6.736, 4.027], [-6.315, 4.967], [-5.807, 5.864], [-5.217, 6.709], [-4.551, 7.495], [-3.814, 8.216], [-3.014, 8.864], [-2.156, 9.435], [-1.248, 9.922], [-0.299, 10.323], [0.684, 10.633], [1.691, 10.85], [2.714, 10.972], [3.744, 10.997], [4.772, 10.926], [5.789, 10.759]], 0.61);
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(-60, -3, 65.8) * millimeter, "topCenter" : vector(-60, -3, 70) * millimeter, "radius" : 1.6 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(-60, -8, 62) * millimeter, "topCenter" : vector(-60, -53.01, 62) * millimeter, "radius" : 4.15 * millimeter });
    fCylinder(context, C1 + "o5", { "bottomCenter" : vector(-60, -53, 62) * millimeter, "topCenter" : vector(-60, -67.9, 62) * millimeter, "radius" : 4 * millimeter });
    fCylinder(context, C1 + "o6", { "bottomCenter" : vector(-60, 4.25, 62) * millimeter, "topCenter" : vector(-60, -8.01, 62) * millimeter, "radius" : 3.6 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2QVLWelle_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV L: QV-Getriebe Welle mit Zapfen fuer 6200 (ein Teil, Exzenter e 3,5, M8-Kern)", color(0.93, 0.55, 0.2));
}

function p2_p2QVLRing(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2QVLRing_a0";
    pgOp(context, A0 + "s0", vector(-60, -53, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-7.5, 0], [-7.494, -0.36], [-7.476, -0.719], [-7.447, -1.078], [-7.406, -1.436], [-7.353, -1.792], [-7.289, -2.146], [-7.213, -2.498], [-7.125, -2.847], [-7.026, -3.193], [-6.916, -3.536], [-6.795, -3.875], [-6.663, -4.21], [-6.519, -4.54], [-6.366, -4.865], [-6.201, -5.185], [-6.026, -5.5], [-5.841, -5.809], [-5.646, -6.111], [-5.441, -6.407], [-5.227, -6.696], [-5.003, -6.978], [-4.77, -7.253], [-4.529, -7.519], [-4.278, -7.778], [-4.019, -8.028], [-3.753, -8.27], [-3.478, -8.503], [-3.196, -8.727], [-2.907, -8.941], [-2.611, -9.146], [-2.309, -9.341], [-2, -9.526], [-1.685, -9.701], [-1.365, -9.866], [-1.04, -10.02], [-0.71, -10.163], [-0.375, -10.295], [-0.036, -10.416], [0.307, -10.526], [0.653, -10.625], [1.002, -10.713], [1.354, -10.789], [1.708, -10.853], [2.064, -10.906], [2.422, -10.947], [2.781, -10.976], [3.14, -10.994], [3.5, -11], [3.86, -10.994], [4.219, -10.976], [4.578, -10.947], [4.936, -10.906], [5.292, -10.853], [5.646, -10.789], [5.998, -10.713], [6.347, -10.625], [6.693, -10.526], [7.036, -10.416], [7.375, -10.295], [7.71, -10.163], [8.04, -10.02], [8.365, -9.866], [8.685, -9.701], [9, -9.526], [9.309, -9.341], [9.611, -9.146], [9.907, -8.941], [10.196, -8.727], [10.478, -8.503], [10.753, -8.27], [11.02, -8.028], [11.278, -7.778], [11.528, -7.519], [11.77, -7.253], [12.003, -6.978], [12.227, -6.696], [12.441, -6.407], [12.646, -6.111], [12.841, -5.809], [13.026, -5.5], [13.201, -5.185], [13.366, -4.865], [13.52, -4.54], [13.663, -4.21], [13.795, -3.875], [13.916, -3.536], [14.026, -3.193], [14.125, -2.847], [14.213, -2.498], [14.289, -2.146], [14.353, -1.792], [14.406, -1.436], [14.447, -1.078], [14.476, -0.719], [14.494, -0.36], [14.5, 0], [14.494, 0.36], [14.476, 0.719], [14.447, 1.078], [14.406, 1.436], [14.353, 1.792], [14.289, 2.146], [14.213, 2.498], [14.125, 2.847], [14.026, 3.193], [13.916, 3.536], [13.795, 3.875], [13.663, 4.21], [13.52, 4.54], [13.366, 4.865], [13.201, 5.185], [13.026, 5.5], [12.841, 5.809], [12.646, 6.111], [12.441, 6.407], [12.227, 6.696], [12.003, 6.978], [11.77, 7.253], [11.528, 7.519], [11.278, 7.778], [11.02, 8.028], [10.753, 8.27], [10.478, 8.503], [10.196, 8.727], [9.907, 8.941], [9.611, 9.146], [9.309, 9.341], [9, 9.526], [8.685, 9.701], [8.365, 9.866], [8.04, 10.02], [7.71, 10.163], [7.375, 10.295], [7.036, 10.416], [6.693, 10.526], [6.347, 10.625], [5.998, 10.713], [5.646, 10.789], [5.292, 10.853], [4.936, 10.906], [4.578, 10.947], [4.219, 10.976], [3.86, 10.994], [3.5, 11], [3.14, 10.994], [2.781, 10.976], [2.422, 10.947], [2.064, 10.906], [1.708, 10.853], [1.354, 10.789], [1.002, 10.713], [0.653, 10.625], [0.307, 10.526], [-0.036, 10.416], [-0.375, 10.295], [-0.71, 10.163], [-1.04, 10.02], [-1.365, 9.866], [-1.685, 9.701], [-2, 9.526], [-2.309, 9.341], [-2.611, 9.146], [-2.907, 8.941], [-3.196, 8.727], [-3.478, 8.503], [-3.753, 8.27], [-4.019, 8.028], [-4.278, 7.778], [-4.529, 7.519], [-4.77, 7.253], [-5.003, 6.978], [-5.227, 6.696], [-5.441, 6.407], [-5.646, 6.111], [-5.841, 5.809], [-6.026, 5.5], [-6.201, 5.185], [-6.366, 4.865], [-6.519, 4.54], [-6.663, 4.21], [-6.795, 3.875], [-6.916, 3.536], [-7.026, 3.193], [-7.125, 2.847], [-7.213, 2.498], [-7.289, 2.146], [-7.353, 1.792], [-7.406, 1.436], [-7.447, 1.078], [-7.476, 0.719], [-7.494, 0.36]], 3.3);
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-60, -56.29, 62) * millimeter, "topCenter" : vector(-60, -58, 62) * millimeter, "radius" : 6.75 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2QVLRing_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2QVLRing_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-60, -52, 62) * millimeter, "topCenter" : vector(-60, -59, 62) * millimeter, "radius" : 5.3 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2QVLRing_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV L: QV Distanzring zwischen 6203 und 6200 (lose, e 3,5)", color(0.93, 0.55, 0.2));
}

function p2_p2QVLHuelse(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2QVLHuelse_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-56.5, -29, 62) * millimeter, "topCenter" : vector(-56.5, -54, 62) * millimeter, "radius" : 22.7 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2QVLHuelse_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2QVLHuelse_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-56.5, -28, 62) * millimeter, "topCenter" : vector(-56.5, -53, 62) * millimeter, "radius" : 20.2 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(-56.5, -52, 62) * millimeter, "topCenter" : vector(-56.5, -55, 62) * millimeter, "radius" : 17.5 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2QVLHuelse_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV L: QV Lagerhuelse weit (Wand 2,5, ueber beide 6203)", color(0.93, 0.55, 0.2));
}

function p2_p2QVLHohlrad(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2QVLHohlrad_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-60, -8.4, 62) * millimeter, "topCenter" : vector(-60, -19.4, 62) * millimeter, "radius" : 36.5 * millimeter });
    coneOp(context, A0 + "s1", vector(-60, -8.4, 62) * millimeter, vector(-60, -9.5, 62) * millimeter, 37.6, 36.5);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2QVLHohlrad_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2QVLHohlrad_c1";
    pgOp(context, C1 + "o0", vector(-60, -8.3, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-1.056, -31.832], [-0.947, -32.216], [-0.823, -32.6], [-0.682, -32.983], [-0.528, -33.366], [-0.36, -33.748], [0, -33.75], [0.36, -33.748], [0.528, -33.366], [0.682, -32.983], [0.823, -32.6], [0.947, -32.216], [1.056, -31.832], [1.539, -31.813], [2.021, -31.786], [2.166, -32.157], [2.328, -32.527], [2.504, -32.895], [2.695, -33.261], [2.899, -33.625], [3.257, -33.592], [3.616, -33.556], [3.746, -33.159], [3.863, -32.763], [3.965, -32.368], [4.052, -31.974], [4.123, -31.582], [4.602, -31.516], [5.08, -31.442], [5.26, -31.798], [5.456, -32.15], [5.667, -32.5], [5.892, -32.846], [6.13, -33.188], [6.484, -33.121], [6.837, -33.05], [6.929, -32.643], [7.007, -32.237], [7.071, -31.834], [7.119, -31.434], [7.152, -31.037], [7.622, -30.924], [8.091, -30.805], [8.304, -31.142], [8.534, -31.474], [8.777, -31.801], [9.035, -32.124], [9.305, -32.442], [9.651, -32.341], [9.995, -32.236], [10.047, -31.822], [10.085, -31.411], [10.11, -31.003], [10.12, -30.6], [10.114, -30.201], [10.571, -30.044], [11.026, -29.881], [11.271, -30.195], [11.531, -30.503], [11.806, -30.805], [12.093, -31.102], [12.393, -31.392], [12.727, -31.258], [13.06, -31.121], [13.071, -30.703], [13.07, -30.291], [13.055, -29.883], [13.026, -29.48], [12.982, -29.084], [13.422, -28.884], [13.858, -28.677], [14.133, -28.966], [14.421, -29.248], [14.724, -29.522], [15.038, -29.789], [15.365, -30.05], [15.684, -29.884], [16.002, -29.715], [15.973, -29.299], [15.932, -28.888], [15.878, -28.483], [15.81, -28.086], [15.728, -27.696], [16.147, -27.454], [16.561, -27.206], [16.862, -27.467], [17.177, -27.719], [17.504, -27.963], [17.843, -28.199], [18.193, -28.427], [18.495, -28.231], [18.796, -28.032], [18.727, -27.62], [18.646, -27.215], [18.553, -26.818], [18.447, -26.429], [18.328, -26.048], [18.721, -25.767], [19.11, -25.48], [19.434, -25.711], [19.772, -25.932], [20.121, -26.143], [20.481, -26.345], [20.852, -26.538], [21.134, -26.314], [21.413, -26.087], [21.305, -25.684], [21.186, -25.289], [21.055, -24.902], [20.912, -24.525], [20.756, -24.158], [21.12, -23.84], [21.48, -23.517], [21.825, -23.716], [22.183, -23.903], [22.551, -24.079], [22.928, -24.245], [23.316, -24.402], [23.575, -24.151], [23.831, -23.899], [23.684, -23.508], [23.527, -23.126], [23.36, -22.754], [23.181, -22.392], [22.991, -22.042], [23.323, -21.69], [23.649, -21.334], [24.012, -21.498], [24.386, -21.65], [24.769, -21.79], [25.162, -21.919], [25.562, -22.037], [25.796, -21.763], [26.026, -21.487], [25.843, -21.112], [25.649, -20.747], [25.447, -20.393], [25.234, -20.05], [25.011, -19.72], [25.307, -19.338], [25.598, -18.952], [25.975, -19.081], [26.362, -19.196], [26.757, -19.298], [27.16, -19.389], [27.57, -19.467], [27.776, -19.172], [27.979, -18.875], [27.759, -18.519], [27.532, -18.175], [27.296, -17.842], [27.052, -17.521], [26.797, -17.214], [27.056, -16.805], [27.307, -16.393], [27.695, -16.485], [28.091, -16.562], [28.494, -16.626], [28.904, -16.677], [29.32, -16.716], [29.496, -16.402], [29.67, -16.086], [29.417, -15.754], [29.158, -15.433], [28.891, -15.124], [28.616, -14.829], [28.334, -14.547], [28.551, -14.116], [28.762, -13.681], [29.157, -13.735], [29.559, -13.773], [29.966, -13.798], [30.379, -13.809], [30.796, -13.808], [30.942, -13.479], [31.084, -13.148], [30.8, -12.841], [30.511, -12.546], [30.216, -12.265], [29.914, -11.997], [29.605, -11.745], [29.78, -11.294], [29.948, -10.841], [30.346, -10.856], [30.75, -10.856], [31.158, -10.841], [31.57, -10.813], [31.985, -10.771], [32.098, -10.429], [32.208, -10.086], [31.896, -9.808], [31.579, -9.543], [31.258, -9.292], [30.932, -9.054], [30.601, -8.832], [30.731, -8.367], [30.855, -7.9], [31.253, -7.877], [31.654, -7.838], [32.059, -7.784], [32.466, -7.715], [32.875, -7.634], [32.955, -7.283], [33.031, -6.931], [32.694, -6.684], [32.353, -6.451], [32.009, -6.231], [31.662, -6.027], [31.31, -5.838], [31.395, -5.362], [31.473, -4.885], [31.867, -4.824], [32.263, -4.746], [32.66, -4.653], [33.059, -4.546], [33.459, -4.425], [33.504, -4.068], [33.545, -3.71], [33.186, -3.498], [32.825, -3.298], [32.461, -3.113], [32.095, -2.943], [31.728, -2.789], [31.766, -2.307], [31.798, -1.825], [32.184, -1.726], [32.57, -1.61], [32.957, -1.479], [33.343, -1.334], [33.73, -1.175], [33.74, -0.816], [33.747, -0.456], [33.369, -0.278], [32.99, -0.115], [32.61, 0.035], [32.23, 0.169], [31.849, 0.286], [31.841, 0.77], [31.825, 1.253], [32.2, 1.389], [32.574, 1.541], [32.946, 1.708], [33.316, 1.89], [33.685, 2.085], [33.661, 2.445], [33.633, 2.804], [33.24, 2.944], [32.847, 3.07], [32.454, 3.182], [32.063, 3.279], [31.672, 3.359], [31.618, 3.839], [31.556, 4.318], [31.916, 4.49], [32.273, 4.678], [32.627, 4.88], [32.978, 5.097], [33.327, 5.327], [33.268, 5.682], [33.206, 6.037], [32.801, 6.138], [32.397, 6.226], [31.996, 6.299], [31.597, 6.358], [31.2, 6.4], [31.1, 6.873], [30.992, 7.344], [31.333, 7.549], [31.671, 7.771], [32.004, 8.006], [32.333, 8.256], [32.657, 8.518], [32.565, 8.866], [32.468, 9.213], [32.055, 9.275], [31.645, 9.323], [31.238, 9.358], [30.836, 9.377], [30.437, 9.382], [30.291, 9.842], [30.138, 10.301], [30.459, 10.538], [30.773, 10.791], [31.082, 11.058], [31.385, 11.338], [31.683, 11.631], [31.557, 11.968], [31.427, 12.304], [31.01, 12.325], [30.598, 12.334], [30.189, 12.329], [29.787, 12.31], [29.39, 12.275], [29.2, 12.72], [29.003, 13.161], [29.299, 13.429], [29.588, 13.71], [29.869, 14.006], [30.144, 14.314], [30.412, 14.634], [30.254, 14.958], [30.093, 15.28], [29.676, 15.261], [29.264, 15.23], [28.859, 15.185], [28.459, 15.127], [28.067, 15.055], [27.836, 15.479], [27.598, 15.899], [27.866, 16.194], [28.126, 16.502], [28.378, 16.823], [28.622, 17.157], [28.858, 17.501], [28.669, 17.808], [28.478, 18.113], [28.064, 18.054], [27.658, 17.983], [27.258, 17.9], [26.867, 17.803], [26.483, 17.693], [26.212, 18.093], [25.934, 18.488], [26.173, 18.808], [26.402, 19.14], [26.622, 19.484], [26.832, 19.839], [27.034, 20.204], [26.817, 20.492], [26.597, 20.777], [26.191, 20.678], [25.793, 20.568], [25.404, 20.447], [25.023, 20.313], [24.652, 20.166], [24.343, 20.538], [24.029, 20.905], [24.236, 21.246], [24.432, 21.599], [24.617, 21.962], [24.792, 22.336], [24.958, 22.719], [24.714, 22.984], [24.467, 23.247], [24.073, 23.109], [23.688, 22.962], [23.311, 22.803], [22.946, 22.633], [22.591, 22.452], [22.248, 22.792], [21.899, 23.127], [22.072, 23.486], [22.233, 23.856], [22.383, 24.235], [22.521, 24.625], [22.649, 25.022], [22.38, 25.262], [22.11, 25.5], [21.73, 25.325], [21.361, 25.141], [21.002, 24.947], [20.654, 24.742], [20.319, 24.527], [19.944, 24.833], [19.565, 25.132], [19.703, 25.506], [19.827, 25.89], [19.939, 26.283], [20.039, 26.683], [20.128, 27.091], [19.838, 27.304], [19.545, 27.514], [19.185, 27.304], [18.835, 27.085], [18.496, 26.857], [18.17, 26.62], [17.856, 26.374], [17.454, 26.642], [17.048, 26.903], [17.149, 27.289], [17.236, 27.683], [17.309, 28.084], [17.37, 28.493], [17.419, 28.907], [17.11, 29.091], [16.799, 29.272], [16.46, 29.028], [16.133, 28.776], [15.818, 28.517], [15.516, 28.25], [15.228, 27.974], [14.801, 28.202], [14.372, 28.423], [14.435, 28.817], [14.483, 29.217], [14.518, 29.624], [14.539, 30.036], [14.548, 30.453], [14.222, 30.607], [13.895, 30.757], [13.582, 30.481], [13.28, 30.199], [12.992, 29.91], [12.717, 29.615], [12.457, 29.313], [12.011, 29.499], [11.562, 29.677], [11.586, 30.075], [11.596, 30.479], [11.591, 30.887], [11.573, 31.299], [11.541, 31.715], [11.202, 31.837], [10.862, 31.954], [10.576, 31.65], [10.303, 31.34], [10.044, 31.025], [9.799, 30.704], [9.569, 30.378], [9.107, 30.52], [8.643, 30.655], [8.63, 31.053], [8.6, 31.456], [8.556, 31.861], [8.498, 32.27], [8.426, 32.681], [8.077, 32.769], [7.727, 32.854], [7.472, 32.523], [7.231, 32.188], [7.003, 31.849], [6.79, 31.507], [6.593, 31.16], [6.119, 31.257], [5.644, 31.346], [5.592, 31.741], [5.524, 32.139], [5.441, 32.538], [5.344, 32.939], [5.232, 33.342], [4.877, 33.396], [4.52, 33.446], [4.298, 33.092], [4.09, 32.735], [3.896, 32.376], [3.717, 32.015], [3.555, 31.651], [3.074, 31.701], [2.593, 31.744], [2.503, 32.133], [2.397, 32.522], [2.275, 32.911], [2.139, 33.301], [1.99, 33.691], [1.631, 33.711], [1.271, 33.726], [1.085, 33.352], [0.912, 32.977], [0.753, 32.601], [0.61, 32.224], [0.483, 31.846], [0, 31.85], [-0.483, 31.846], [-0.61, 32.224], [-0.753, 32.601], [-0.912, 32.977], [-1.085, 33.352], [-1.271, 33.726], [-1.631, 33.711], [-1.99, 33.691], [-2.139, 33.301], [-2.275, 32.911], [-2.397, 32.522], [-2.503, 32.133], [-2.593, 31.744], [-3.074, 31.701], [-3.555, 31.651], [-3.717, 32.015], [-3.896, 32.376], [-4.09, 32.735], [-4.298, 33.092], [-4.52, 33.446], [-4.877, 33.396], [-5.232, 33.342], [-5.344, 32.939], [-5.441, 32.538], [-5.524, 32.139], [-5.592, 31.741], [-5.644, 31.346], [-6.119, 31.257], [-6.593, 31.16], [-6.79, 31.507], [-7.003, 31.849], [-7.231, 32.188], [-7.472, 32.523], [-7.727, 32.854], [-8.077, 32.769], [-8.426, 32.681], [-8.498, 32.27], [-8.556, 31.861], [-8.6, 31.456], [-8.63, 31.053], [-8.643, 30.655], [-9.107, 30.52], [-9.569, 30.378], [-9.799, 30.704], [-10.044, 31.025], [-10.303, 31.34], [-10.576, 31.65], [-10.862, 31.954], [-11.202, 31.837], [-11.541, 31.715], [-11.573, 31.299], [-11.591, 30.887], [-11.596, 30.479], [-11.586, 30.075], [-11.562, 29.677], [-12.011, 29.499], [-12.457, 29.313], [-12.717, 29.615], [-12.992, 29.91], [-13.28, 30.199], [-13.582, 30.481], [-13.895, 30.757], [-14.222, 30.607], [-14.548, 30.453], [-14.539, 30.036], [-14.518, 29.624], [-14.483, 29.217], [-14.435, 28.817], [-14.372, 28.423], [-14.801, 28.202], [-15.228, 27.974], [-15.516, 28.25], [-15.818, 28.517], [-16.133, 28.776], [-16.46, 29.028], [-16.799, 29.272], [-17.11, 29.091], [-17.419, 28.907], [-17.37, 28.493], [-17.309, 28.084], [-17.236, 27.683], [-17.149, 27.289], [-17.048, 26.903], [-17.454, 26.642], [-17.856, 26.374], [-18.17, 26.62], [-18.496, 26.857], [-18.835, 27.085], [-19.185, 27.304], [-19.545, 27.514], [-19.838, 27.304], [-20.128, 27.091], [-20.039, 26.683], [-19.939, 26.283], [-19.827, 25.89], [-19.703, 25.506], [-19.565, 25.132], [-19.944, 24.833], [-20.319, 24.527], [-20.654, 24.742], [-21.002, 24.947], [-21.361, 25.141], [-21.73, 25.325], [-22.11, 25.5], [-22.38, 25.262], [-22.649, 25.022], [-22.521, 24.625], [-22.383, 24.235], [-22.233, 23.856], [-22.072, 23.486], [-21.899, 23.127], [-22.248, 22.792], [-22.591, 22.452], [-22.946, 22.633], [-23.311, 22.803], [-23.688, 22.962], [-24.073, 23.109], [-24.467, 23.247], [-24.714, 22.984], [-24.958, 22.719], [-24.792, 22.336], [-24.617, 21.962], [-24.432, 21.599], [-24.236, 21.246], [-24.029, 20.905], [-24.343, 20.538], [-24.652, 20.166], [-25.023, 20.313], [-25.404, 20.447], [-25.793, 20.568], [-26.191, 20.678], [-26.597, 20.777], [-26.817, 20.492], [-27.034, 20.204], [-26.832, 19.839], [-26.622, 19.484], [-26.402, 19.14], [-26.173, 18.808], [-25.934, 18.488], [-26.212, 18.093], [-26.483, 17.693], [-26.867, 17.803], [-27.258, 17.9], [-27.658, 17.983], [-28.064, 18.054], [-28.478, 18.113], [-28.669, 17.808], [-28.858, 17.501], [-28.622, 17.157], [-28.378, 16.823], [-28.126, 16.502], [-27.866, 16.194], [-27.598, 15.899], [-27.836, 15.479], [-28.067, 15.055], [-28.459, 15.127], [-28.859, 15.185], [-29.264, 15.23], [-29.676, 15.261], [-30.093, 15.28], [-30.254, 14.958], [-30.412, 14.634], [-30.144, 14.314], [-29.869, 14.006], [-29.588, 13.71], [-29.299, 13.429], [-29.003, 13.161], [-29.2, 12.72], [-29.39, 12.275], [-29.787, 12.31], [-30.189, 12.329], [-30.598, 12.334], [-31.01, 12.325], [-31.427, 12.304], [-31.557, 11.968], [-31.683, 11.631], [-31.385, 11.338], [-31.082, 11.058], [-30.773, 10.791], [-30.459, 10.538], [-30.138, 10.301], [-30.291, 9.842], [-30.437, 9.382], [-30.836, 9.377], [-31.238, 9.358], [-31.645, 9.323], [-32.055, 9.275], [-32.468, 9.213], [-32.565, 8.866], [-32.657, 8.518], [-32.333, 8.256], [-32.004, 8.006], [-31.671, 7.771], [-31.333, 7.549], [-30.992, 7.344], [-31.1, 6.873], [-31.2, 6.4], [-31.597, 6.358], [-31.996, 6.299], [-32.397, 6.226], [-32.801, 6.138], [-33.206, 6.037], [-33.268, 5.682], [-33.327, 5.327], [-32.978, 5.097], [-32.627, 4.88], [-32.273, 4.678], [-31.916, 4.49], [-31.556, 4.318], [-31.618, 3.839], [-31.672, 3.359], [-32.063, 3.279], [-32.454, 3.182], [-32.847, 3.07], [-33.24, 2.944], [-33.633, 2.804], [-33.661, 2.445], [-33.685, 2.085], [-33.316, 1.89], [-32.946, 1.708], [-32.574, 1.541], [-32.2, 1.389], [-31.825, 1.253], [-31.841, 0.77], [-31.849, 0.286], [-32.23, 0.169], [-32.61, 0.035], [-32.99, -0.115], [-33.369, -0.278], [-33.747, -0.456], [-33.74, -0.816], [-33.73, -1.175], [-33.343, -1.334], [-32.957, -1.479], [-32.57, -1.61], [-32.184, -1.726], [-31.798, -1.825], [-31.766, -2.307], [-31.728, -2.789], [-32.095, -2.943], [-32.461, -3.113], [-32.825, -3.298], [-33.186, -3.498], [-33.545, -3.71], [-33.504, -4.068], [-33.459, -4.425], [-33.059, -4.546], [-32.66, -4.653], [-32.263, -4.746], [-31.867, -4.824], [-31.473, -4.885], [-31.395, -5.362], [-31.31, -5.838], [-31.662, -6.027], [-32.009, -6.231], [-32.353, -6.451], [-32.694, -6.684], [-33.031, -6.931], [-32.955, -7.283], [-32.875, -7.634], [-32.466, -7.715], [-32.059, -7.784], [-31.654, -7.838], [-31.253, -7.877], [-30.855, -7.9], [-30.731, -8.367], [-30.601, -8.832], [-30.932, -9.054], [-31.258, -9.292], [-31.579, -9.543], [-31.896, -9.808], [-32.208, -10.086], [-32.098, -10.429], [-31.985, -10.771], [-31.57, -10.813], [-31.158, -10.841], [-30.75, -10.856], [-30.346, -10.856], [-29.948, -10.841], [-29.78, -11.294], [-29.605, -11.745], [-29.914, -11.997], [-30.216, -12.265], [-30.511, -12.546], [-30.8, -12.841], [-31.084, -13.148], [-30.942, -13.479], [-30.796, -13.808], [-30.379, -13.809], [-29.966, -13.798], [-29.559, -13.773], [-29.157, -13.735], [-28.762, -13.681], [-28.551, -14.116], [-28.334, -14.547], [-28.616, -14.829], [-28.891, -15.124], [-29.158, -15.433], [-29.417, -15.754], [-29.67, -16.086], [-29.496, -16.402], [-29.32, -16.716], [-28.904, -16.677], [-28.494, -16.626], [-28.091, -16.562], [-27.695, -16.485], [-27.307, -16.393], [-27.056, -16.805], [-26.797, -17.214], [-27.052, -17.521], [-27.296, -17.842], [-27.532, -18.175], [-27.759, -18.519], [-27.979, -18.875], [-27.776, -19.172], [-27.57, -19.467], [-27.16, -19.389], [-26.757, -19.298], [-26.362, -19.196], [-25.975, -19.081], [-25.598, -18.952], [-25.307, -19.338], [-25.011, -19.72], [-25.234, -20.05], [-25.447, -20.393], [-25.649, -20.747], [-25.843, -21.112], [-26.026, -21.487], [-25.796, -21.763], [-25.562, -22.037], [-25.162, -21.919], [-24.769, -21.79], [-24.386, -21.65], [-24.012, -21.498], [-23.649, -21.334], [-23.323, -21.69], [-22.991, -22.042], [-23.181, -22.392], [-23.36, -22.754], [-23.527, -23.126], [-23.684, -23.508], [-23.831, -23.899], [-23.575, -24.151], [-23.316, -24.402], [-22.928, -24.245], [-22.551, -24.079], [-22.183, -23.903], [-21.825, -23.716], [-21.48, -23.517], [-21.12, -23.84], [-20.756, -24.158], [-20.912, -24.525], [-21.055, -24.902], [-21.186, -25.289], [-21.305, -25.684], [-21.413, -26.087], [-21.134, -26.314], [-20.852, -26.538], [-20.481, -26.345], [-20.121, -26.143], [-19.772, -25.932], [-19.434, -25.711], [-19.11, -25.48], [-18.721, -25.767], [-18.328, -26.048], [-18.447, -26.429], [-18.553, -26.818], [-18.646, -27.215], [-18.727, -27.62], [-18.796, -28.032], [-18.495, -28.231], [-18.193, -28.427], [-17.843, -28.199], [-17.504, -27.963], [-17.177, -27.719], [-16.862, -27.467], [-16.561, -27.206], [-16.147, -27.454], [-15.728, -27.696], [-15.81, -28.086], [-15.878, -28.483], [-15.932, -28.888], [-15.973, -29.299], [-16.002, -29.715], [-15.684, -29.884], [-15.365, -30.05], [-15.038, -29.789], [-14.724, -29.522], [-14.421, -29.248], [-14.133, -28.966], [-13.858, -28.677], [-13.422, -28.884], [-12.982, -29.084], [-13.026, -29.48], [-13.055, -29.883], [-13.07, -30.291], [-13.071, -30.703], [-13.06, -31.121], [-12.727, -31.258], [-12.393, -31.392], [-12.093, -31.102], [-11.806, -30.805], [-11.531, -30.503], [-11.271, -30.195], [-11.026, -29.881], [-10.571, -30.044], [-10.114, -30.201], [-10.12, -30.6], [-10.11, -31.003], [-10.085, -31.411], [-10.047, -31.822], [-9.995, -32.236], [-9.651, -32.341], [-9.305, -32.442], [-9.035, -32.124], [-8.777, -31.801], [-8.534, -31.474], [-8.304, -31.142], [-8.091, -30.805], [-7.622, -30.924], [-7.152, -31.037], [-7.119, -31.434], [-7.071, -31.834], [-7.007, -32.237], [-6.929, -32.643], [-6.837, -33.05], [-6.484, -33.121], [-6.13, -33.188], [-5.892, -32.846], [-5.667, -32.5], [-5.456, -32.15], [-5.26, -31.798], [-5.08, -31.442], [-4.602, -31.516], [-4.123, -31.582], [-4.052, -31.974], [-3.965, -32.368], [-3.863, -32.763], [-3.746, -33.159], [-3.616, -33.556], [-3.257, -33.592], [-2.899, -33.625], [-2.695, -33.261], [-2.504, -32.895], [-2.328, -32.527], [-2.166, -32.157], [-2.021, -31.786], [-1.539, -31.813]], 8.1);
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2QVLHohlrad_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "p2QVLHohlrad_a2";
    fCylinder(context, A2 + "s0", { "bottomCenter" : vector(-60, 1.5, 62) * millimeter, "topCenter" : vector(-60, -8.41, 62) * millimeter, "radius" : 37.6 * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "p2QVLHohlrad_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 3";
    const C3 = id + "p2QVLHohlrad_c3";
    fCylinder(context, C3 + "o0", { "bottomCenter" : vector(-60, 2.5, 62) * millimeter, "topCenter" : vector(-60, -8.42, 62) * millimeter, "radius" : 34.4 * millimeter });
    prog[] = "Abziehen Stufe 3";
    cutAll(context, id + "p2QVLHohlrad_x3", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), qCreatedBy(C3, EntityType.BODY));
    prog[] = "Körper Stufe 4";
    const A4 = id + "p2QVLHohlrad_a4";
    fCylinder(context, A4 + "s0", { "bottomCenter" : vector(-60, -8.39, 62) * millimeter, "topCenter" : vector(-60, -16.5, 62) * millimeter, "radius" : 15 * millimeter });
    fCylinder(context, A4 + "s1", { "bottomCenter" : vector(-60, 0.4, 62) * millimeter, "topCenter" : vector(-60, -8.4, 62) * millimeter, "radius" : 12 * millimeter });
    prog[] = "Vereinigen Stufe 4";
    unionAll(context, id + "p2QVLHohlrad_u4", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 5";
    const C5 = id + "p2QVLHohlrad_c5";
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
    cutAll(context, id + "p2QVLHohlrad_x5", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]), qCreatedBy(C5, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]), "QV L: QV-Getriebe Hohlrad 65 Zaehne innen, Modul 1 (radial M3x8, Kragen mit Steckloechern)", color(0.93, 0.55, 0.2));
}

function p2_p2QVLRitzel(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2QVLRitzel_a0";
    pgOp(context, A0 + "s0", vector(-60, 3.5, 36) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-0.65, -5.21], [-0.757, -6.061], [-0.738, -6.324], [-0.673, -6.59], [-0.576, -6.859], [-0.45, -7.127], [-0.297, -7.394], [0, -7.4], [0.297, -7.394], [0.45, -7.127], [0.576, -6.859], [0.673, -6.59], [0.738, -6.324], [0.757, -6.061], [0.65, -5.21], [1.256, -5.097], [1.845, -4.915], [2.147, -5.718], [2.285, -5.942], [2.466, -6.149], [2.677, -6.341], [2.914, -6.52], [3.173, -6.685], [3.439, -6.552], [3.699, -6.409], [3.711, -6.102], [3.698, -5.806], [3.659, -5.523], [3.592, -5.256], [3.487, -5.015], [2.997, -4.311], [3.481, -3.93], [3.918, -3.495], [4.558, -4.066], [4.785, -4.199], [5.041, -4.298], [5.318, -4.371], [5.61, -4.419], [5.917, -4.445], [6.09, -4.204], [6.254, -3.956], [6.121, -3.679], [5.972, -3.422], [5.806, -3.19], [5.623, -2.985], [5.418, -2.82], [4.657, -2.424], [4.909, -1.862], [5.093, -1.274], [5.926, -1.482], [6.189, -1.495], [6.461, -1.463], [6.74, -1.399], [7.021, -1.306], [7.304, -1.186], [7.346, -0.892], [7.376, -0.597], [7.13, -0.412], [6.878, -0.255], [6.624, -0.126], [6.366, -0.03], [6.108, 0.021], [5.25, 0.018], [5.212, 0.633], [5.102, 1.239], [5.935, 1.442], [6.174, 1.552], [6.401, 1.707], [6.618, 1.893], [6.824, 2.107], [7.019, 2.345], [6.919, 2.624], [6.808, 2.9], [6.505, 2.948], [6.209, 2.971], [5.923, 2.967], [5.651, 2.932], [5.399, 2.857], [4.64, 2.455], [4.321, 2.982], [3.941, 3.468], [4.585, 4.035], [4.745, 4.244], [4.874, 4.487], [4.98, 4.752], [5.063, 5.037], [5.125, 5.338], [4.907, 5.539], [4.681, 5.731], [4.389, 5.633], [4.117, 5.516], [3.866, 5.38], [3.641, 5.222], [3.453, 5.038], [2.968, 4.331], [2.44, 4.649], [1.878, 4.902], [2.185, 5.704], [2.23, 5.963], [2.231, 6.238], [2.201, 6.522], [2.143, 6.813], [2.058, 7.108], [1.771, 7.185], [1.481, 7.25], [1.269, 7.028], [1.082, 6.798], [0.923, 6.56], [0.797, 6.316], [0.716, 6.066], [0.615, 5.214], [0, 5.25], [-0.615, 5.214], [-0.716, 6.066], [-0.797, 6.316], [-0.923, 6.56], [-1.082, 6.798], [-1.269, 7.028], [-1.481, 7.25], [-1.771, 7.185], [-2.058, 7.108], [-2.143, 6.813], [-2.201, 6.522], [-2.231, 6.238], [-2.23, 5.963], [-2.185, 5.704], [-1.878, 4.902], [-2.44, 4.649], [-2.968, 4.331], [-3.453, 5.038], [-3.641, 5.222], [-3.866, 5.38], [-4.117, 5.516], [-4.389, 5.633], [-4.681, 5.731], [-4.907, 5.539], [-5.125, 5.338], [-5.063, 5.037], [-4.98, 4.752], [-4.874, 4.487], [-4.745, 4.244], [-4.585, 4.035], [-3.941, 3.468], [-4.321, 2.982], [-4.64, 2.455], [-5.399, 2.857], [-5.651, 2.932], [-5.923, 2.967], [-6.209, 2.971], [-6.505, 2.948], [-6.808, 2.9], [-6.919, 2.624], [-7.019, 2.345], [-6.824, 2.107], [-6.618, 1.893], [-6.401, 1.707], [-6.174, 1.552], [-5.935, 1.442], [-5.102, 1.239], [-5.212, 0.633], [-5.25, 0.018], [-6.108, 0.021], [-6.366, -0.03], [-6.624, -0.126], [-6.878, -0.255], [-7.13, -0.412], [-7.376, -0.597], [-7.346, -0.892], [-7.304, -1.186], [-7.021, -1.306], [-6.74, -1.399], [-6.461, -1.463], [-6.189, -1.495], [-5.926, -1.482], [-5.093, -1.274], [-4.909, -1.862], [-4.657, -2.424], [-5.418, -2.82], [-5.623, -2.985], [-5.806, -3.19], [-5.972, -3.422], [-6.121, -3.679], [-6.254, -3.956], [-6.09, -4.204], [-5.917, -4.445], [-5.61, -4.419], [-5.318, -4.371], [-5.041, -4.298], [-4.785, -4.199], [-4.558, -4.066], [-3.918, -3.495], [-3.481, -3.93], [-2.997, -4.311], [-3.487, -5.015], [-3.592, -5.256], [-3.659, -5.523], [-3.698, -5.806], [-3.711, -6.102], [-3.699, -6.409], [-3.439, -6.552], [-3.173, -6.685], [-2.914, -6.52], [-2.677, -6.341], [-2.466, -6.149], [-2.285, -5.942], [-2.147, -5.718], [-1.845, -4.915], [-1.256, -5.097]], 19.3);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2QVLRitzel_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2QVLRitzel_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-61.95, -5.9, 36) * millimeter, "topCenter" : vector(-68.7, -5.9, 36) * millimeter, "radius" : 2.1 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(-67.1, -5.9, 36) * millimeter, "topCenter" : vector(-68.7, -5.9, 36) * millimeter, "radius" : 2.5 * millimeter });
    pgOp(context, C1 + "o2", vector(-60, -3.99, 36) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-2.25, -1.581], [-2.071, -1.809], [-1.869, -2.017], [-1.647, -2.202], [-1.406, -2.363], [-1.15, -2.498], [-0.881, -2.605], [-0.602, -2.683], [-0.316, -2.732], [-0.027, -2.75], [0.262, -2.737], [0.549, -2.695], [0.829, -2.622], [1.1, -2.52], [1.359, -2.39], [1.603, -2.234], [1.829, -2.053], [2.035, -1.849], [2.218, -1.625], [2.377, -1.383], [2.509, -1.125], [2.614, -0.855], [2.689, -0.575], [2.735, -0.289], [2.75, 0], [2.735, 0.289], [2.689, 0.575], [2.614, 0.855], [2.509, 1.125], [2.377, 1.383], [2.218, 1.625], [2.035, 1.849], [1.829, 2.053], [1.603, 2.234], [1.359, 2.39], [1.1, 2.52], [0.829, 2.622], [0.549, 2.695], [0.262, 2.737], [-0.027, 2.75], [-0.316, 2.732], [-0.602, 2.683], [-0.881, 2.605], [-1.15, 2.498], [-1.406, 2.363], [-1.647, 2.202], [-1.869, 2.017], [-2.071, 1.809], [-2.25, 1.581]], 12.81);
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(-60, 4.5, 36) * millimeter, "topCenter" : vector(-60, -4, 36) * millimeter, "radius" : 2.9 * millimeter });
    coneOp(context, C1 + "o4", vector(-60, 3.51, 36) * millimeter, vector(-60, 2.9, 36) * millimeter, 3.5, 2.9);
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2QVLRitzel_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "p2QVLRitzel_a2";
    fCuboid(context, A2 + "s0", { "corner1" : vector(-63.05, -5.2, 32.95) * millimeter, "corner2" : vector(-61.8, -5, 39.05) * millimeter });
    fCuboid(context, A2 + "s1", { "corner1" : vector(-63.05, -10.5, 32.95) * millimeter, "corner2" : vector(-61.8, -10.3, 39.05) * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "p2QVLRitzel_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), "QV L: QV-Getriebe Ritzel 13 Zaehne, Modul 1 (NEMA-Welle, 2 Quetschstege, M5-Madenschraube, v2 Zaehne durchgehend, langer Schaft)", color(0.93, 0.55, 0.2));
}

function p2_p2QVLGetriebeplatte(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2QVLGetriebeplatte_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-105, 4, 13.5) * millimeter, "corner2" : vector(-15, 8, 82) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-60, 4.01, 62) * millimeter, "topCenter" : vector(-60, 1, 62) * millimeter, "radius" : 11 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-100, 4.01, 47) * millimeter, "topCenter" : vector(-100, -20, 47) * millimeter, "radius" : 4.5 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(-100, 4.01, 77) * millimeter, "topCenter" : vector(-100, -20, 77) * millimeter, "radius" : 4.5 * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(-20, 4.01, 47) * millimeter, "topCenter" : vector(-20, -20, 47) * millimeter, "radius" : 4.5 * millimeter });
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(-20, 4.01, 77) * millimeter, "topCenter" : vector(-20, -20, 77) * millimeter, "radius" : 4.5 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2QVLGetriebeplatte_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2QVLGetriebeplatte_c1";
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
    cutAll(context, id + "p2QVLGetriebeplatte_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV L: QV-Getriebe Getriebeplatte (Motor, Wellenlager, 4 Pfosten an den Rahmen)", color(0.93, 0.55, 0.2));
}

function p2_p2QVLL6203H(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2QVLL6203H_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-56.5, -29, 62) * millimeter, "topCenter" : vector(-56.5, -41, 62) * millimeter, "radius" : 20 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2QVLL6203H_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2QVLL6203H_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-56.5, -28, 62) * millimeter, "topCenter" : vector(-56.5, -42, 62) * millimeter, "radius" : 8.5 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2QVLL6203H_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV L: Lager 6203 hinten (Dummy)", color(0.65, 0.67, 0.7));
}

function p2_p2QVLL6203V(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2QVLL6203V_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-56.5, -41, 62) * millimeter, "topCenter" : vector(-56.5, -53, 62) * millimeter, "radius" : 20 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2QVLL6203V_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2QVLL6203V_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-56.5, -40, 62) * millimeter, "topCenter" : vector(-56.5, -54, 62) * millimeter, "radius" : 8.5 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2QVLL6203V_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV L: Lager 6203 vorn (Dummy)", color(0.65, 0.67, 0.7));
}

function p2_p2QVLL6200(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2QVLL6200_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-60, -58.2, 62) * millimeter, "topCenter" : vector(-60, -67.2, 62) * millimeter, "radius" : 15 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2QVLL6200_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2QVLL6200_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-60, -57.2, 62) * millimeter, "topCenter" : vector(-60, -68.2, 62) * millimeter, "radius" : 5 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2QVLL6200_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV L: Lager 6200 (Dummy)", color(0.65, 0.67, 0.7));
}

function p2_p2QVLM8(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2QVLM8_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-60, -8, 62) * millimeter, "topCenter" : vector(-60, -67.26, 62) * millimeter, "radius" : 4 * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-60, 2.75, 62) * millimeter, "topCenter" : vector(-60, -8.01, 62) * millimeter, "radius" : 3.5 * millimeter });
    pgOp(context, A0 + "s2", vector(-60, -67.25, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[7.5, 0], [3.75, 6.495], [-3.75, 6.495], [-7.5, 0], [-3.75, -6.495], [3.75, -6.495]], 5.3);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2QVLM8_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV L: M8 x 70 DIN 933 (Stahlkern, Dummy)", color(0.65, 0.67, 0.7));
}

function p2_p2QVLNema(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2QVLNema_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-81.15, 8, 14.85) * millimeter, "corner2" : vector(-38.85, 48, 57.15) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(-68, 36, 4.85) * millimeter, "corner2" : vector(-52, 48, 14.95) * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-60, 8.1, 36) * millimeter, "topCenter" : vector(-60, 6, 36) * millimeter, "radius" : 11 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(-60, 8, 36) * millimeter, "topCenter" : vector(-60, -16, 36) * millimeter, "radius" : 2.5 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2QVLNema_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV L: NEMA 17 (Dummy, mit Stecker und Kabelbogen nach unten)", color(0.3, 0.3, 0.32));
}

function p2_p2RiegelUL(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2RiegelUL_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-110, -20, 2.4) * millimeter, "corner2" : vector(-10, -14, 40) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(-110, -62, 2.4) * millimeter, "corner2" : vector(-10, -19.99, 7.4) * millimeter });
    pgOp(context, A0 + "s2", vector(-110, 0, 0) * millimeter, vector(0, 1, 0), vector(0, 0, 1), [[-14.01, 2.4], [16, 2.4], [-14.01, 38]], 4.5);
    pgOp(context, A0 + "s3", vector(-14.5, 0, 0) * millimeter, vector(0, 1, 0), vector(0, 0, 1), [[-14.01, 2.4], [16, 2.4], [-14.01, 38]], 4.5);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2RiegelUL_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2RiegelUL_c1";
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
    cutAll(context, id + "p2RiegelUL_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Riegel unten L (mit Fuß)", color(0.78, 0.8, 0.82));
}

function p2_p2RiegelOL(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2RiegelOL_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-110, -20, 84) * millimeter, "corner2" : vector(-10, -14, 106) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2RiegelOL_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2RiegelOL_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-60, -21, 62) * millimeter, "topCenter" : vector(-60, -13, 62) * millimeter, "radius" : 37.5 * millimeter });
    pgOp(context, C1 + "o1", vector(0, -13, 0) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-14.5, 77], [-14.606, 78.073], [-14.919, 79.105], [-15.427, 80.056], [-16.111, 80.889], [-16.944, 81.573], [-17.895, 82.081], [-18.927, 82.394], [-20, 82.5], [-100, 82.5], [-101.073, 82.394], [-102.105, 82.081], [-103.056, 81.573], [-103.889, 80.889], [-104.573, 80.056], [-105.081, 79.105], [-105.394, 78.073], [-105.5, 77], [-105.5, 47], [-105.394, 45.927], [-105.081, 44.895], [-104.573, 43.944], [-103.889, 43.111], [-103.056, 42.427], [-102.105, 41.919], [-101.073, 41.606], [-100, 41.5], [-20, 41.5], [-18.927, 41.606], [-17.895, 41.919], [-16.944, 42.427], [-16.111, 43.111], [-15.427, 43.944], [-14.919, 44.895], [-14.606, 45.927], [-14.5, 47]], 8);
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(-86, -21, 95.5) * millimeter, "topCenter" : vector(-86, -13, 95.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(-34, -21, 95.5) * millimeter, "topCenter" : vector(-34, -13, 95.5) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2RiegelOL_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Riegel oben L (am QV verschraubt)", color(0.78, 0.8, 0.82));
}

function p2_p2QVRPlatte(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2QVRPlatte_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(15.5, -26, 20.35) * millimeter, "corner2" : vector(104.5, -20, 103.65) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(34, -31, 20.35) * millimeter, "corner2" : vector(86, -25.99, 23.35) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(34, -31, 100.65) * millimeter, "corner2" : vector(86, -25.99, 103.65) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2QVRPlatte_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2QVRPlatte_c1";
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
    cutAll(context, id + "p2QVRPlatte_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV R: QV-Rahmen v2 Bodenplatte (Anschlagleisten, 6 x M3 von hinten in die Ambosse)", color(0.93, 0.55, 0.2));
}

function p2_p2QVRAmbossO(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2QVRAmbossO_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(24.5, -60, 90.5) * millimeter, "corner2" : vector(95.5, -26, 100.5) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(24.5, -33.181, 86.5) * millimeter, "corner2" : vector(34.5, -31.181, 90.51) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(24.5, -50.819, 86.5) * millimeter, "corner2" : vector(34.5, -48.819, 90.51) * millimeter });
    fCuboid(context, A0 + "s3", { "corner1" : vector(85.5, -33.181, 86.5) * millimeter, "corner2" : vector(95.5, -31.181, 90.51) * millimeter });
    fCuboid(context, A0 + "s4", { "corner1" : vector(85.5, -50.819, 86.5) * millimeter, "corner2" : vector(95.5, -48.819, 90.51) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2QVRAmbossO_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2QVRAmbossO_c1";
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
    cutAll(context, id + "p2QVRAmbossO_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV R: QV-Rahmen v2 Amboss oben (10 dick)", color(0.93, 0.55, 0.2));
}

function p2_p2QVRAmbossU(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2QVRAmbossU_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(24.5, -60, 23.5) * millimeter, "corner2" : vector(95.5, -26, 33.5) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(24.5, -33.181, 33.49) * millimeter, "corner2" : vector(34.5, -31.181, 37.5) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(24.5, -50.819, 33.49) * millimeter, "corner2" : vector(34.5, -48.819, 37.5) * millimeter });
    fCuboid(context, A0 + "s3", { "corner1" : vector(85.5, -33.181, 33.49) * millimeter, "corner2" : vector(95.5, -31.181, 37.5) * millimeter });
    fCuboid(context, A0 + "s4", { "corner1" : vector(85.5, -50.819, 33.49) * millimeter, "corner2" : vector(95.5, -48.819, 37.5) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2QVRAmbossU_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2QVRAmbossU_c1";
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
    cutAll(context, id + "p2QVRAmbossU_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV R: QV-Rahmen v2 Amboss unten (gleiches Teil, 180° gedreht)", color(0.93, 0.55, 0.2));
}

function p2_p2QVRSteg(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2QVRSteg_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(24.5, -67.2, 20.35) * millimeter, "corner2" : vector(95.5, -60, 103.65) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(34, -60.01, 20.35) * millimeter, "corner2" : vector(86, -55, 23.35) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(34, -60.01, 100.65) * millimeter, "corner2" : vector(86, -55, 103.65) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2QVRSteg_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2QVRSteg_c1";
    fCuboid(context, C1 + "o0", { "corner1" : vector(35.5, -68.2, 34) * millimeter, "corner2" : vector(84.5, -59, 90) * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2QVRSteg_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "p2QVRSteg_a2";
    fCuboid(context, A2 + "s0", { "corner1" : vector(51, -67.2, 33.9) * millimeter, "corner2" : vector(69, -60, 90.1) * millimeter });
    fCylinder(context, A2 + "s1", { "bottomCenter" : vector(60, -57, 62) * millimeter, "topCenter" : vector(60, -67.2, 62) * millimeter, "radius" : 18 * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "p2QVRSteg_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 3";
    const C3 = id + "p2QVRSteg_c3";
    fCylinder(context, C3 + "o0", { "bottomCenter" : vector(60, -58.2, 62) * millimeter, "topCenter" : vector(60, -68.2, 62) * millimeter, "radius" : 15.15 * millimeter });
    fCylinder(context, C3 + "o1", { "bottomCenter" : vector(60, -56, 62) * millimeter, "topCenter" : vector(60, -58.21, 62) * millimeter, "radius" : 12.25 * millimeter });
    coneOp(context, C3 + "o2", vector(60, -66.6, 62) * millimeter, vector(60, -67.21, 62) * millimeter, 15.15, 15.75);
    fCylinder(context, C3 + "o3", { "bottomCenter" : vector(34, -59, 28.5) * millimeter, "topCenter" : vector(34, -68.2, 28.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o4", { "bottomCenter" : vector(34, -59, 95.5) * millimeter, "topCenter" : vector(34, -68.2, 95.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o5", { "bottomCenter" : vector(86, -59, 28.5) * millimeter, "topCenter" : vector(86, -68.2, 28.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C3 + "o6", { "bottomCenter" : vector(86, -59, 95.5) * millimeter, "topCenter" : vector(86, -68.2, 95.5) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 3";
    cutAll(context, id + "p2QVRSteg_x3", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), qCreatedBy(C3, EntityType.BODY));
    prog[] = "Körper Stufe 4";
    const A4 = id + "p2QVRSteg_a4";
    pgOp(context, A4 + "s0", vector(60, -58.2, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[13.154, 7.017], [13.543, 7.242], [13.043, 8.108], [12.654, 7.883]], 8.2);
    pgOp(context, A4 + "s1", vector(60, -58.2, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[0.5, 14.9], [0.5, 15.35], [-0.5, 15.35], [-0.5, 14.9]], 8.2);
    pgOp(context, A4 + "s2", vector(60, -58.2, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-12.654, 7.883], [-13.043, 8.108], [-13.543, 7.242], [-13.154, 7.017]], 8.2);
    pgOp(context, A4 + "s3", vector(60, -58.2, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-13.154, -7.017], [-13.543, -7.242], [-13.043, -8.108], [-12.654, -7.883]], 8.2);
    pgOp(context, A4 + "s4", vector(60, -58.2, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-0.5, -14.9], [-0.5, -15.35], [0.5, -15.35], [0.5, -14.9]], 8.2);
    pgOp(context, A4 + "s5", vector(60, -58.2, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[12.654, -7.883], [13.043, -8.108], [13.543, -7.242], [13.154, -7.017]], 8.2);
    prog[] = "Vereinigen Stufe 4";
    unionAll(context, id + "p2QVRSteg_u4", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]), "QV R: QV-Rahmen v2 Steg vorn mit Gegenlager 6200 (7,2 dick)", color(0.93, 0.55, 0.2));
}

function p2_p2QVRWelle(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2QVRWelle_a0";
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
    unionAll(context, id + "p2QVRWelle_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2QVRWelle_c1";
    fCuboid(context, C1 + "o0", { "corner1" : vector(68.5, -19.4, 48) * millimeter, "corner2" : vector(74, -6.5, 76) * millimeter });
    fCuboid(context, C1 + "o1", { "corner1" : vector(46, -19.4, 48) * millimeter, "corner2" : vector(51.5, -6.5, 76) * millimeter });
    pgOp(context, C1 + "o2", vector(60, -28.4, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[6.786, 10.498], [5.623, 11.164], [4.396, 11.701], [3.119, 12.105], [1.805, 12.369], [0.471, 12.491], [-0.869, 12.47], [-2.198, 12.305], [-3.503, 11.999], [-4.767, 11.555], [-5.976, 10.979], [-7.117, 10.276], [-8.176, 9.456], [-9.141, 8.526], [-10.001, 7.499], [-10.746, 6.386], [-11.368, 5.199], [-11.859, 3.952], [-12.214, 2.66], [-12.428, 1.338], [-12.5, 0], [-12.428, -1.338], [-12.214, -2.66], [-11.859, -3.952], [-11.368, -5.199], [-10.746, -6.386], [-10.001, -7.499], [-9.141, -8.526], [-8.176, -9.456], [-7.117, -10.276], [-5.976, -10.979], [-4.767, -11.555], [-3.503, -11.999], [-2.198, -12.305], [-0.869, -12.47], [0.471, -12.491], [1.805, -12.369], [3.119, -12.105], [4.396, -11.701], [5.623, -11.164], [6.786, -10.498], [5.789, -10.759], [4.772, -10.926], [3.744, -10.997], [2.714, -10.972], [1.691, -10.85], [0.684, -10.633], [-0.299, -10.323], [-1.248, -9.922], [-2.156, -9.435], [-3.014, -8.864], [-3.814, -8.216], [-4.551, -7.495], [-5.217, -6.709], [-5.807, -5.864], [-6.315, -4.967], [-6.736, -4.027], [-7.068, -3.052], [-7.307, -2.05], [-7.452, -1.029], [-7.5, 0], [-7.452, 1.029], [-7.307, 2.05], [-7.068, 3.052], [-6.736, 4.027], [-6.315, 4.967], [-5.807, 5.864], [-5.217, 6.709], [-4.551, 7.495], [-3.814, 8.216], [-3.014, 8.864], [-2.156, 9.435], [-1.248, 9.922], [-0.299, 10.323], [0.684, 10.633], [1.691, 10.85], [2.714, 10.972], [3.744, 10.997], [4.772, 10.926], [5.789, 10.759]], 0.61);
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(60, -3, 65.8) * millimeter, "topCenter" : vector(60, -3, 70) * millimeter, "radius" : 1.6 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(60, -8, 62) * millimeter, "topCenter" : vector(60, -53.01, 62) * millimeter, "radius" : 4.15 * millimeter });
    fCylinder(context, C1 + "o5", { "bottomCenter" : vector(60, -53, 62) * millimeter, "topCenter" : vector(60, -67.9, 62) * millimeter, "radius" : 4 * millimeter });
    fCylinder(context, C1 + "o6", { "bottomCenter" : vector(60, 4.25, 62) * millimeter, "topCenter" : vector(60, -8.01, 62) * millimeter, "radius" : 3.6 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2QVRWelle_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV R: QV-Getriebe Welle mit Zapfen fuer 6200 (ein Teil, Exzenter e 3,5, M8-Kern)", color(0.93, 0.55, 0.2));
}

function p2_p2QVRRing(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2QVRRing_a0";
    pgOp(context, A0 + "s0", vector(60, -53, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-7.5, 0], [-7.494, -0.36], [-7.476, -0.719], [-7.447, -1.078], [-7.406, -1.436], [-7.353, -1.792], [-7.289, -2.146], [-7.213, -2.498], [-7.125, -2.847], [-7.026, -3.193], [-6.916, -3.536], [-6.795, -3.875], [-6.663, -4.21], [-6.519, -4.54], [-6.366, -4.865], [-6.201, -5.185], [-6.026, -5.5], [-5.841, -5.809], [-5.646, -6.111], [-5.441, -6.407], [-5.227, -6.696], [-5.003, -6.978], [-4.77, -7.253], [-4.529, -7.519], [-4.278, -7.778], [-4.019, -8.028], [-3.753, -8.27], [-3.478, -8.503], [-3.196, -8.727], [-2.907, -8.941], [-2.611, -9.146], [-2.309, -9.341], [-2, -9.526], [-1.685, -9.701], [-1.365, -9.866], [-1.04, -10.02], [-0.71, -10.163], [-0.375, -10.295], [-0.036, -10.416], [0.307, -10.526], [0.653, -10.625], [1.002, -10.713], [1.354, -10.789], [1.708, -10.853], [2.064, -10.906], [2.422, -10.947], [2.781, -10.976], [3.14, -10.994], [3.5, -11], [3.86, -10.994], [4.219, -10.976], [4.578, -10.947], [4.936, -10.906], [5.292, -10.853], [5.646, -10.789], [5.998, -10.713], [6.347, -10.625], [6.693, -10.526], [7.036, -10.416], [7.375, -10.295], [7.71, -10.163], [8.04, -10.02], [8.365, -9.866], [8.685, -9.701], [9, -9.526], [9.309, -9.341], [9.611, -9.146], [9.907, -8.941], [10.196, -8.727], [10.478, -8.503], [10.753, -8.27], [11.02, -8.028], [11.278, -7.778], [11.528, -7.519], [11.77, -7.253], [12.003, -6.978], [12.227, -6.696], [12.441, -6.407], [12.646, -6.111], [12.841, -5.809], [13.026, -5.5], [13.201, -5.185], [13.366, -4.865], [13.52, -4.54], [13.663, -4.21], [13.795, -3.875], [13.916, -3.536], [14.026, -3.193], [14.125, -2.847], [14.213, -2.498], [14.289, -2.146], [14.353, -1.792], [14.406, -1.436], [14.447, -1.078], [14.476, -0.719], [14.494, -0.36], [14.5, 0], [14.494, 0.36], [14.476, 0.719], [14.447, 1.078], [14.406, 1.436], [14.353, 1.792], [14.289, 2.146], [14.213, 2.498], [14.125, 2.847], [14.026, 3.193], [13.916, 3.536], [13.795, 3.875], [13.663, 4.21], [13.52, 4.54], [13.366, 4.865], [13.201, 5.185], [13.026, 5.5], [12.841, 5.809], [12.646, 6.111], [12.441, 6.407], [12.227, 6.696], [12.003, 6.978], [11.77, 7.253], [11.528, 7.519], [11.278, 7.778], [11.02, 8.028], [10.753, 8.27], [10.478, 8.503], [10.196, 8.727], [9.907, 8.941], [9.611, 9.146], [9.309, 9.341], [9, 9.526], [8.685, 9.701], [8.365, 9.866], [8.04, 10.02], [7.71, 10.163], [7.375, 10.295], [7.036, 10.416], [6.693, 10.526], [6.347, 10.625], [5.998, 10.713], [5.646, 10.789], [5.292, 10.853], [4.936, 10.906], [4.578, 10.947], [4.219, 10.976], [3.86, 10.994], [3.5, 11], [3.14, 10.994], [2.781, 10.976], [2.422, 10.947], [2.064, 10.906], [1.708, 10.853], [1.354, 10.789], [1.002, 10.713], [0.653, 10.625], [0.307, 10.526], [-0.036, 10.416], [-0.375, 10.295], [-0.71, 10.163], [-1.04, 10.02], [-1.365, 9.866], [-1.685, 9.701], [-2, 9.526], [-2.309, 9.341], [-2.611, 9.146], [-2.907, 8.941], [-3.196, 8.727], [-3.478, 8.503], [-3.753, 8.27], [-4.019, 8.028], [-4.278, 7.778], [-4.529, 7.519], [-4.77, 7.253], [-5.003, 6.978], [-5.227, 6.696], [-5.441, 6.407], [-5.646, 6.111], [-5.841, 5.809], [-6.026, 5.5], [-6.201, 5.185], [-6.366, 4.865], [-6.519, 4.54], [-6.663, 4.21], [-6.795, 3.875], [-6.916, 3.536], [-7.026, 3.193], [-7.125, 2.847], [-7.213, 2.498], [-7.289, 2.146], [-7.353, 1.792], [-7.406, 1.436], [-7.447, 1.078], [-7.476, 0.719], [-7.494, 0.36]], 3.3);
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(60, -56.29, 62) * millimeter, "topCenter" : vector(60, -58, 62) * millimeter, "radius" : 6.75 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2QVRRing_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2QVRRing_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(60, -52, 62) * millimeter, "topCenter" : vector(60, -59, 62) * millimeter, "radius" : 5.3 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2QVRRing_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV R: QV Distanzring zwischen 6203 und 6200 (lose, e 3,5)", color(0.93, 0.55, 0.2));
}

function p2_p2QVRHuelse(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2QVRHuelse_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(63.5, -29, 62) * millimeter, "topCenter" : vector(63.5, -54, 62) * millimeter, "radius" : 22.7 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2QVRHuelse_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2QVRHuelse_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(63.5, -28, 62) * millimeter, "topCenter" : vector(63.5, -53, 62) * millimeter, "radius" : 20.2 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(63.5, -52, 62) * millimeter, "topCenter" : vector(63.5, -55, 62) * millimeter, "radius" : 17.5 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2QVRHuelse_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV R: QV Lagerhuelse weit (Wand 2,5, ueber beide 6203)", color(0.93, 0.55, 0.2));
}

function p2_p2QVRHohlrad(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2QVRHohlrad_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(60, -8.4, 62) * millimeter, "topCenter" : vector(60, -19.4, 62) * millimeter, "radius" : 36.5 * millimeter });
    coneOp(context, A0 + "s1", vector(60, -8.4, 62) * millimeter, vector(60, -9.5, 62) * millimeter, 37.6, 36.5);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2QVRHohlrad_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2QVRHohlrad_c1";
    pgOp(context, C1 + "o0", vector(60, -8.3, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-1.056, -31.832], [-0.947, -32.216], [-0.823, -32.6], [-0.682, -32.983], [-0.528, -33.366], [-0.36, -33.748], [0, -33.75], [0.36, -33.748], [0.528, -33.366], [0.682, -32.983], [0.823, -32.6], [0.947, -32.216], [1.056, -31.832], [1.539, -31.813], [2.021, -31.786], [2.166, -32.157], [2.328, -32.527], [2.504, -32.895], [2.695, -33.261], [2.899, -33.625], [3.257, -33.592], [3.616, -33.556], [3.746, -33.159], [3.863, -32.763], [3.965, -32.368], [4.052, -31.974], [4.123, -31.582], [4.602, -31.516], [5.08, -31.442], [5.26, -31.798], [5.456, -32.15], [5.667, -32.5], [5.892, -32.846], [6.13, -33.188], [6.484, -33.121], [6.837, -33.05], [6.929, -32.643], [7.007, -32.237], [7.071, -31.834], [7.119, -31.434], [7.152, -31.037], [7.622, -30.924], [8.091, -30.805], [8.304, -31.142], [8.534, -31.474], [8.777, -31.801], [9.035, -32.124], [9.305, -32.442], [9.651, -32.341], [9.995, -32.236], [10.047, -31.822], [10.085, -31.411], [10.11, -31.003], [10.12, -30.6], [10.114, -30.201], [10.571, -30.044], [11.026, -29.881], [11.271, -30.195], [11.531, -30.503], [11.806, -30.805], [12.093, -31.102], [12.393, -31.392], [12.727, -31.258], [13.06, -31.121], [13.071, -30.703], [13.07, -30.291], [13.055, -29.883], [13.026, -29.48], [12.982, -29.084], [13.422, -28.884], [13.858, -28.677], [14.133, -28.966], [14.421, -29.248], [14.724, -29.522], [15.038, -29.789], [15.365, -30.05], [15.684, -29.884], [16.002, -29.715], [15.973, -29.299], [15.932, -28.888], [15.878, -28.483], [15.81, -28.086], [15.728, -27.696], [16.147, -27.454], [16.561, -27.206], [16.862, -27.467], [17.177, -27.719], [17.504, -27.963], [17.843, -28.199], [18.193, -28.427], [18.495, -28.231], [18.796, -28.032], [18.727, -27.62], [18.646, -27.215], [18.553, -26.818], [18.447, -26.429], [18.328, -26.048], [18.721, -25.767], [19.11, -25.48], [19.434, -25.711], [19.772, -25.932], [20.121, -26.143], [20.481, -26.345], [20.852, -26.538], [21.134, -26.314], [21.413, -26.087], [21.305, -25.684], [21.186, -25.289], [21.055, -24.902], [20.912, -24.525], [20.756, -24.158], [21.12, -23.84], [21.48, -23.517], [21.825, -23.716], [22.183, -23.903], [22.551, -24.079], [22.928, -24.245], [23.316, -24.402], [23.575, -24.151], [23.831, -23.899], [23.684, -23.508], [23.527, -23.126], [23.36, -22.754], [23.181, -22.392], [22.991, -22.042], [23.323, -21.69], [23.649, -21.334], [24.012, -21.498], [24.386, -21.65], [24.769, -21.79], [25.162, -21.919], [25.562, -22.037], [25.796, -21.763], [26.026, -21.487], [25.843, -21.112], [25.649, -20.747], [25.447, -20.393], [25.234, -20.05], [25.011, -19.72], [25.307, -19.338], [25.598, -18.952], [25.975, -19.081], [26.362, -19.196], [26.757, -19.298], [27.16, -19.389], [27.57, -19.467], [27.776, -19.172], [27.979, -18.875], [27.759, -18.519], [27.532, -18.175], [27.296, -17.842], [27.052, -17.521], [26.797, -17.214], [27.056, -16.805], [27.307, -16.393], [27.695, -16.485], [28.091, -16.562], [28.494, -16.626], [28.904, -16.677], [29.32, -16.716], [29.496, -16.402], [29.67, -16.086], [29.417, -15.754], [29.158, -15.433], [28.891, -15.124], [28.616, -14.829], [28.334, -14.547], [28.551, -14.116], [28.762, -13.681], [29.157, -13.735], [29.559, -13.773], [29.966, -13.798], [30.379, -13.809], [30.796, -13.808], [30.942, -13.479], [31.084, -13.148], [30.8, -12.841], [30.511, -12.546], [30.216, -12.265], [29.914, -11.997], [29.605, -11.745], [29.78, -11.294], [29.948, -10.841], [30.346, -10.856], [30.75, -10.856], [31.158, -10.841], [31.57, -10.813], [31.985, -10.771], [32.098, -10.429], [32.208, -10.086], [31.896, -9.808], [31.579, -9.543], [31.258, -9.292], [30.932, -9.054], [30.601, -8.832], [30.731, -8.367], [30.855, -7.9], [31.253, -7.877], [31.654, -7.838], [32.059, -7.784], [32.466, -7.715], [32.875, -7.634], [32.955, -7.283], [33.031, -6.931], [32.694, -6.684], [32.353, -6.451], [32.009, -6.231], [31.662, -6.027], [31.31, -5.838], [31.395, -5.362], [31.473, -4.885], [31.867, -4.824], [32.263, -4.746], [32.66, -4.653], [33.059, -4.546], [33.459, -4.425], [33.504, -4.068], [33.545, -3.71], [33.186, -3.498], [32.825, -3.298], [32.461, -3.113], [32.095, -2.943], [31.728, -2.789], [31.766, -2.307], [31.798, -1.825], [32.184, -1.726], [32.57, -1.61], [32.957, -1.479], [33.343, -1.334], [33.73, -1.175], [33.74, -0.816], [33.747, -0.456], [33.369, -0.278], [32.99, -0.115], [32.61, 0.035], [32.23, 0.169], [31.849, 0.286], [31.841, 0.77], [31.825, 1.253], [32.2, 1.389], [32.574, 1.541], [32.946, 1.708], [33.316, 1.89], [33.685, 2.085], [33.661, 2.445], [33.633, 2.804], [33.24, 2.944], [32.847, 3.07], [32.454, 3.182], [32.063, 3.279], [31.672, 3.359], [31.618, 3.839], [31.556, 4.318], [31.916, 4.49], [32.273, 4.678], [32.627, 4.88], [32.978, 5.097], [33.327, 5.327], [33.268, 5.682], [33.206, 6.037], [32.801, 6.138], [32.397, 6.226], [31.996, 6.299], [31.597, 6.358], [31.2, 6.4], [31.1, 6.873], [30.992, 7.344], [31.333, 7.549], [31.671, 7.771], [32.004, 8.006], [32.333, 8.256], [32.657, 8.518], [32.565, 8.866], [32.468, 9.213], [32.055, 9.275], [31.645, 9.323], [31.238, 9.358], [30.836, 9.377], [30.437, 9.382], [30.291, 9.842], [30.138, 10.301], [30.459, 10.538], [30.773, 10.791], [31.082, 11.058], [31.385, 11.338], [31.683, 11.631], [31.557, 11.968], [31.427, 12.304], [31.01, 12.325], [30.598, 12.334], [30.189, 12.329], [29.787, 12.31], [29.39, 12.275], [29.2, 12.72], [29.003, 13.161], [29.299, 13.429], [29.588, 13.71], [29.869, 14.006], [30.144, 14.314], [30.412, 14.634], [30.254, 14.958], [30.093, 15.28], [29.676, 15.261], [29.264, 15.23], [28.859, 15.185], [28.459, 15.127], [28.067, 15.055], [27.836, 15.479], [27.598, 15.899], [27.866, 16.194], [28.126, 16.502], [28.378, 16.823], [28.622, 17.157], [28.858, 17.501], [28.669, 17.808], [28.478, 18.113], [28.064, 18.054], [27.658, 17.983], [27.258, 17.9], [26.867, 17.803], [26.483, 17.693], [26.212, 18.093], [25.934, 18.488], [26.173, 18.808], [26.402, 19.14], [26.622, 19.484], [26.832, 19.839], [27.034, 20.204], [26.817, 20.492], [26.597, 20.777], [26.191, 20.678], [25.793, 20.568], [25.404, 20.447], [25.023, 20.313], [24.652, 20.166], [24.343, 20.538], [24.029, 20.905], [24.236, 21.246], [24.432, 21.599], [24.617, 21.962], [24.792, 22.336], [24.958, 22.719], [24.714, 22.984], [24.467, 23.247], [24.073, 23.109], [23.688, 22.962], [23.311, 22.803], [22.946, 22.633], [22.591, 22.452], [22.248, 22.792], [21.899, 23.127], [22.072, 23.486], [22.233, 23.856], [22.383, 24.235], [22.521, 24.625], [22.649, 25.022], [22.38, 25.262], [22.11, 25.5], [21.73, 25.325], [21.361, 25.141], [21.002, 24.947], [20.654, 24.742], [20.319, 24.527], [19.944, 24.833], [19.565, 25.132], [19.703, 25.506], [19.827, 25.89], [19.939, 26.283], [20.039, 26.683], [20.128, 27.091], [19.838, 27.304], [19.545, 27.514], [19.185, 27.304], [18.835, 27.085], [18.496, 26.857], [18.17, 26.62], [17.856, 26.374], [17.454, 26.642], [17.048, 26.903], [17.149, 27.289], [17.236, 27.683], [17.309, 28.084], [17.37, 28.493], [17.419, 28.907], [17.11, 29.091], [16.799, 29.272], [16.46, 29.028], [16.133, 28.776], [15.818, 28.517], [15.516, 28.25], [15.228, 27.974], [14.801, 28.202], [14.372, 28.423], [14.435, 28.817], [14.483, 29.217], [14.518, 29.624], [14.539, 30.036], [14.548, 30.453], [14.222, 30.607], [13.895, 30.757], [13.582, 30.481], [13.28, 30.199], [12.992, 29.91], [12.717, 29.615], [12.457, 29.313], [12.011, 29.499], [11.562, 29.677], [11.586, 30.075], [11.596, 30.479], [11.591, 30.887], [11.573, 31.299], [11.541, 31.715], [11.202, 31.837], [10.862, 31.954], [10.576, 31.65], [10.303, 31.34], [10.044, 31.025], [9.799, 30.704], [9.569, 30.378], [9.107, 30.52], [8.643, 30.655], [8.63, 31.053], [8.6, 31.456], [8.556, 31.861], [8.498, 32.27], [8.426, 32.681], [8.077, 32.769], [7.727, 32.854], [7.472, 32.523], [7.231, 32.188], [7.003, 31.849], [6.79, 31.507], [6.593, 31.16], [6.119, 31.257], [5.644, 31.346], [5.592, 31.741], [5.524, 32.139], [5.441, 32.538], [5.344, 32.939], [5.232, 33.342], [4.877, 33.396], [4.52, 33.446], [4.298, 33.092], [4.09, 32.735], [3.896, 32.376], [3.717, 32.015], [3.555, 31.651], [3.074, 31.701], [2.593, 31.744], [2.503, 32.133], [2.397, 32.522], [2.275, 32.911], [2.139, 33.301], [1.99, 33.691], [1.631, 33.711], [1.271, 33.726], [1.085, 33.352], [0.912, 32.977], [0.753, 32.601], [0.61, 32.224], [0.483, 31.846], [0, 31.85], [-0.483, 31.846], [-0.61, 32.224], [-0.753, 32.601], [-0.912, 32.977], [-1.085, 33.352], [-1.271, 33.726], [-1.631, 33.711], [-1.99, 33.691], [-2.139, 33.301], [-2.275, 32.911], [-2.397, 32.522], [-2.503, 32.133], [-2.593, 31.744], [-3.074, 31.701], [-3.555, 31.651], [-3.717, 32.015], [-3.896, 32.376], [-4.09, 32.735], [-4.298, 33.092], [-4.52, 33.446], [-4.877, 33.396], [-5.232, 33.342], [-5.344, 32.939], [-5.441, 32.538], [-5.524, 32.139], [-5.592, 31.741], [-5.644, 31.346], [-6.119, 31.257], [-6.593, 31.16], [-6.79, 31.507], [-7.003, 31.849], [-7.231, 32.188], [-7.472, 32.523], [-7.727, 32.854], [-8.077, 32.769], [-8.426, 32.681], [-8.498, 32.27], [-8.556, 31.861], [-8.6, 31.456], [-8.63, 31.053], [-8.643, 30.655], [-9.107, 30.52], [-9.569, 30.378], [-9.799, 30.704], [-10.044, 31.025], [-10.303, 31.34], [-10.576, 31.65], [-10.862, 31.954], [-11.202, 31.837], [-11.541, 31.715], [-11.573, 31.299], [-11.591, 30.887], [-11.596, 30.479], [-11.586, 30.075], [-11.562, 29.677], [-12.011, 29.499], [-12.457, 29.313], [-12.717, 29.615], [-12.992, 29.91], [-13.28, 30.199], [-13.582, 30.481], [-13.895, 30.757], [-14.222, 30.607], [-14.548, 30.453], [-14.539, 30.036], [-14.518, 29.624], [-14.483, 29.217], [-14.435, 28.817], [-14.372, 28.423], [-14.801, 28.202], [-15.228, 27.974], [-15.516, 28.25], [-15.818, 28.517], [-16.133, 28.776], [-16.46, 29.028], [-16.799, 29.272], [-17.11, 29.091], [-17.419, 28.907], [-17.37, 28.493], [-17.309, 28.084], [-17.236, 27.683], [-17.149, 27.289], [-17.048, 26.903], [-17.454, 26.642], [-17.856, 26.374], [-18.17, 26.62], [-18.496, 26.857], [-18.835, 27.085], [-19.185, 27.304], [-19.545, 27.514], [-19.838, 27.304], [-20.128, 27.091], [-20.039, 26.683], [-19.939, 26.283], [-19.827, 25.89], [-19.703, 25.506], [-19.565, 25.132], [-19.944, 24.833], [-20.319, 24.527], [-20.654, 24.742], [-21.002, 24.947], [-21.361, 25.141], [-21.73, 25.325], [-22.11, 25.5], [-22.38, 25.262], [-22.649, 25.022], [-22.521, 24.625], [-22.383, 24.235], [-22.233, 23.856], [-22.072, 23.486], [-21.899, 23.127], [-22.248, 22.792], [-22.591, 22.452], [-22.946, 22.633], [-23.311, 22.803], [-23.688, 22.962], [-24.073, 23.109], [-24.467, 23.247], [-24.714, 22.984], [-24.958, 22.719], [-24.792, 22.336], [-24.617, 21.962], [-24.432, 21.599], [-24.236, 21.246], [-24.029, 20.905], [-24.343, 20.538], [-24.652, 20.166], [-25.023, 20.313], [-25.404, 20.447], [-25.793, 20.568], [-26.191, 20.678], [-26.597, 20.777], [-26.817, 20.492], [-27.034, 20.204], [-26.832, 19.839], [-26.622, 19.484], [-26.402, 19.14], [-26.173, 18.808], [-25.934, 18.488], [-26.212, 18.093], [-26.483, 17.693], [-26.867, 17.803], [-27.258, 17.9], [-27.658, 17.983], [-28.064, 18.054], [-28.478, 18.113], [-28.669, 17.808], [-28.858, 17.501], [-28.622, 17.157], [-28.378, 16.823], [-28.126, 16.502], [-27.866, 16.194], [-27.598, 15.899], [-27.836, 15.479], [-28.067, 15.055], [-28.459, 15.127], [-28.859, 15.185], [-29.264, 15.23], [-29.676, 15.261], [-30.093, 15.28], [-30.254, 14.958], [-30.412, 14.634], [-30.144, 14.314], [-29.869, 14.006], [-29.588, 13.71], [-29.299, 13.429], [-29.003, 13.161], [-29.2, 12.72], [-29.39, 12.275], [-29.787, 12.31], [-30.189, 12.329], [-30.598, 12.334], [-31.01, 12.325], [-31.427, 12.304], [-31.557, 11.968], [-31.683, 11.631], [-31.385, 11.338], [-31.082, 11.058], [-30.773, 10.791], [-30.459, 10.538], [-30.138, 10.301], [-30.291, 9.842], [-30.437, 9.382], [-30.836, 9.377], [-31.238, 9.358], [-31.645, 9.323], [-32.055, 9.275], [-32.468, 9.213], [-32.565, 8.866], [-32.657, 8.518], [-32.333, 8.256], [-32.004, 8.006], [-31.671, 7.771], [-31.333, 7.549], [-30.992, 7.344], [-31.1, 6.873], [-31.2, 6.4], [-31.597, 6.358], [-31.996, 6.299], [-32.397, 6.226], [-32.801, 6.138], [-33.206, 6.037], [-33.268, 5.682], [-33.327, 5.327], [-32.978, 5.097], [-32.627, 4.88], [-32.273, 4.678], [-31.916, 4.49], [-31.556, 4.318], [-31.618, 3.839], [-31.672, 3.359], [-32.063, 3.279], [-32.454, 3.182], [-32.847, 3.07], [-33.24, 2.944], [-33.633, 2.804], [-33.661, 2.445], [-33.685, 2.085], [-33.316, 1.89], [-32.946, 1.708], [-32.574, 1.541], [-32.2, 1.389], [-31.825, 1.253], [-31.841, 0.77], [-31.849, 0.286], [-32.23, 0.169], [-32.61, 0.035], [-32.99, -0.115], [-33.369, -0.278], [-33.747, -0.456], [-33.74, -0.816], [-33.73, -1.175], [-33.343, -1.334], [-32.957, -1.479], [-32.57, -1.61], [-32.184, -1.726], [-31.798, -1.825], [-31.766, -2.307], [-31.728, -2.789], [-32.095, -2.943], [-32.461, -3.113], [-32.825, -3.298], [-33.186, -3.498], [-33.545, -3.71], [-33.504, -4.068], [-33.459, -4.425], [-33.059, -4.546], [-32.66, -4.653], [-32.263, -4.746], [-31.867, -4.824], [-31.473, -4.885], [-31.395, -5.362], [-31.31, -5.838], [-31.662, -6.027], [-32.009, -6.231], [-32.353, -6.451], [-32.694, -6.684], [-33.031, -6.931], [-32.955, -7.283], [-32.875, -7.634], [-32.466, -7.715], [-32.059, -7.784], [-31.654, -7.838], [-31.253, -7.877], [-30.855, -7.9], [-30.731, -8.367], [-30.601, -8.832], [-30.932, -9.054], [-31.258, -9.292], [-31.579, -9.543], [-31.896, -9.808], [-32.208, -10.086], [-32.098, -10.429], [-31.985, -10.771], [-31.57, -10.813], [-31.158, -10.841], [-30.75, -10.856], [-30.346, -10.856], [-29.948, -10.841], [-29.78, -11.294], [-29.605, -11.745], [-29.914, -11.997], [-30.216, -12.265], [-30.511, -12.546], [-30.8, -12.841], [-31.084, -13.148], [-30.942, -13.479], [-30.796, -13.808], [-30.379, -13.809], [-29.966, -13.798], [-29.559, -13.773], [-29.157, -13.735], [-28.762, -13.681], [-28.551, -14.116], [-28.334, -14.547], [-28.616, -14.829], [-28.891, -15.124], [-29.158, -15.433], [-29.417, -15.754], [-29.67, -16.086], [-29.496, -16.402], [-29.32, -16.716], [-28.904, -16.677], [-28.494, -16.626], [-28.091, -16.562], [-27.695, -16.485], [-27.307, -16.393], [-27.056, -16.805], [-26.797, -17.214], [-27.052, -17.521], [-27.296, -17.842], [-27.532, -18.175], [-27.759, -18.519], [-27.979, -18.875], [-27.776, -19.172], [-27.57, -19.467], [-27.16, -19.389], [-26.757, -19.298], [-26.362, -19.196], [-25.975, -19.081], [-25.598, -18.952], [-25.307, -19.338], [-25.011, -19.72], [-25.234, -20.05], [-25.447, -20.393], [-25.649, -20.747], [-25.843, -21.112], [-26.026, -21.487], [-25.796, -21.763], [-25.562, -22.037], [-25.162, -21.919], [-24.769, -21.79], [-24.386, -21.65], [-24.012, -21.498], [-23.649, -21.334], [-23.323, -21.69], [-22.991, -22.042], [-23.181, -22.392], [-23.36, -22.754], [-23.527, -23.126], [-23.684, -23.508], [-23.831, -23.899], [-23.575, -24.151], [-23.316, -24.402], [-22.928, -24.245], [-22.551, -24.079], [-22.183, -23.903], [-21.825, -23.716], [-21.48, -23.517], [-21.12, -23.84], [-20.756, -24.158], [-20.912, -24.525], [-21.055, -24.902], [-21.186, -25.289], [-21.305, -25.684], [-21.413, -26.087], [-21.134, -26.314], [-20.852, -26.538], [-20.481, -26.345], [-20.121, -26.143], [-19.772, -25.932], [-19.434, -25.711], [-19.11, -25.48], [-18.721, -25.767], [-18.328, -26.048], [-18.447, -26.429], [-18.553, -26.818], [-18.646, -27.215], [-18.727, -27.62], [-18.796, -28.032], [-18.495, -28.231], [-18.193, -28.427], [-17.843, -28.199], [-17.504, -27.963], [-17.177, -27.719], [-16.862, -27.467], [-16.561, -27.206], [-16.147, -27.454], [-15.728, -27.696], [-15.81, -28.086], [-15.878, -28.483], [-15.932, -28.888], [-15.973, -29.299], [-16.002, -29.715], [-15.684, -29.884], [-15.365, -30.05], [-15.038, -29.789], [-14.724, -29.522], [-14.421, -29.248], [-14.133, -28.966], [-13.858, -28.677], [-13.422, -28.884], [-12.982, -29.084], [-13.026, -29.48], [-13.055, -29.883], [-13.07, -30.291], [-13.071, -30.703], [-13.06, -31.121], [-12.727, -31.258], [-12.393, -31.392], [-12.093, -31.102], [-11.806, -30.805], [-11.531, -30.503], [-11.271, -30.195], [-11.026, -29.881], [-10.571, -30.044], [-10.114, -30.201], [-10.12, -30.6], [-10.11, -31.003], [-10.085, -31.411], [-10.047, -31.822], [-9.995, -32.236], [-9.651, -32.341], [-9.305, -32.442], [-9.035, -32.124], [-8.777, -31.801], [-8.534, -31.474], [-8.304, -31.142], [-8.091, -30.805], [-7.622, -30.924], [-7.152, -31.037], [-7.119, -31.434], [-7.071, -31.834], [-7.007, -32.237], [-6.929, -32.643], [-6.837, -33.05], [-6.484, -33.121], [-6.13, -33.188], [-5.892, -32.846], [-5.667, -32.5], [-5.456, -32.15], [-5.26, -31.798], [-5.08, -31.442], [-4.602, -31.516], [-4.123, -31.582], [-4.052, -31.974], [-3.965, -32.368], [-3.863, -32.763], [-3.746, -33.159], [-3.616, -33.556], [-3.257, -33.592], [-2.899, -33.625], [-2.695, -33.261], [-2.504, -32.895], [-2.328, -32.527], [-2.166, -32.157], [-2.021, -31.786], [-1.539, -31.813]], 8.1);
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2QVRHohlrad_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "p2QVRHohlrad_a2";
    fCylinder(context, A2 + "s0", { "bottomCenter" : vector(60, 1.5, 62) * millimeter, "topCenter" : vector(60, -8.41, 62) * millimeter, "radius" : 37.6 * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "p2QVRHohlrad_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 3";
    const C3 = id + "p2QVRHohlrad_c3";
    fCylinder(context, C3 + "o0", { "bottomCenter" : vector(60, 2.5, 62) * millimeter, "topCenter" : vector(60, -8.42, 62) * millimeter, "radius" : 34.4 * millimeter });
    prog[] = "Abziehen Stufe 3";
    cutAll(context, id + "p2QVRHohlrad_x3", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), qCreatedBy(C3, EntityType.BODY));
    prog[] = "Körper Stufe 4";
    const A4 = id + "p2QVRHohlrad_a4";
    fCylinder(context, A4 + "s0", { "bottomCenter" : vector(60, -8.39, 62) * millimeter, "topCenter" : vector(60, -16.5, 62) * millimeter, "radius" : 15 * millimeter });
    fCylinder(context, A4 + "s1", { "bottomCenter" : vector(60, 0.4, 62) * millimeter, "topCenter" : vector(60, -8.4, 62) * millimeter, "radius" : 12 * millimeter });
    prog[] = "Vereinigen Stufe 4";
    unionAll(context, id + "p2QVRHohlrad_u4", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 5";
    const C5 = id + "p2QVRHohlrad_c5";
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
    cutAll(context, id + "p2QVRHohlrad_x5", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]), qCreatedBy(C5, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]), "QV R: QV-Getriebe Hohlrad 65 Zaehne innen, Modul 1 (radial M3x8, Kragen mit Steckloechern)", color(0.93, 0.55, 0.2));
}

function p2_p2QVRRitzel(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2QVRRitzel_a0";
    pgOp(context, A0 + "s0", vector(60, 3.5, 36) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-0.65, -5.21], [-0.757, -6.061], [-0.738, -6.324], [-0.673, -6.59], [-0.576, -6.859], [-0.45, -7.127], [-0.297, -7.394], [0, -7.4], [0.297, -7.394], [0.45, -7.127], [0.576, -6.859], [0.673, -6.59], [0.738, -6.324], [0.757, -6.061], [0.65, -5.21], [1.256, -5.097], [1.845, -4.915], [2.147, -5.718], [2.285, -5.942], [2.466, -6.149], [2.677, -6.341], [2.914, -6.52], [3.173, -6.685], [3.439, -6.552], [3.699, -6.409], [3.711, -6.102], [3.698, -5.806], [3.659, -5.523], [3.592, -5.256], [3.487, -5.015], [2.997, -4.311], [3.481, -3.93], [3.918, -3.495], [4.558, -4.066], [4.785, -4.199], [5.041, -4.298], [5.318, -4.371], [5.61, -4.419], [5.917, -4.445], [6.09, -4.204], [6.254, -3.956], [6.121, -3.679], [5.972, -3.422], [5.806, -3.19], [5.623, -2.985], [5.418, -2.82], [4.657, -2.424], [4.909, -1.862], [5.093, -1.274], [5.926, -1.482], [6.189, -1.495], [6.461, -1.463], [6.74, -1.399], [7.021, -1.306], [7.304, -1.186], [7.346, -0.892], [7.376, -0.597], [7.13, -0.412], [6.878, -0.255], [6.624, -0.126], [6.366, -0.03], [6.108, 0.021], [5.25, 0.018], [5.212, 0.633], [5.102, 1.239], [5.935, 1.442], [6.174, 1.552], [6.401, 1.707], [6.618, 1.893], [6.824, 2.107], [7.019, 2.345], [6.919, 2.624], [6.808, 2.9], [6.505, 2.948], [6.209, 2.971], [5.923, 2.967], [5.651, 2.932], [5.399, 2.857], [4.64, 2.455], [4.321, 2.982], [3.941, 3.468], [4.585, 4.035], [4.745, 4.244], [4.874, 4.487], [4.98, 4.752], [5.063, 5.037], [5.125, 5.338], [4.907, 5.539], [4.681, 5.731], [4.389, 5.633], [4.117, 5.516], [3.866, 5.38], [3.641, 5.222], [3.453, 5.038], [2.968, 4.331], [2.44, 4.649], [1.878, 4.902], [2.185, 5.704], [2.23, 5.963], [2.231, 6.238], [2.201, 6.522], [2.143, 6.813], [2.058, 7.108], [1.771, 7.185], [1.481, 7.25], [1.269, 7.028], [1.082, 6.798], [0.923, 6.56], [0.797, 6.316], [0.716, 6.066], [0.615, 5.214], [0, 5.25], [-0.615, 5.214], [-0.716, 6.066], [-0.797, 6.316], [-0.923, 6.56], [-1.082, 6.798], [-1.269, 7.028], [-1.481, 7.25], [-1.771, 7.185], [-2.058, 7.108], [-2.143, 6.813], [-2.201, 6.522], [-2.231, 6.238], [-2.23, 5.963], [-2.185, 5.704], [-1.878, 4.902], [-2.44, 4.649], [-2.968, 4.331], [-3.453, 5.038], [-3.641, 5.222], [-3.866, 5.38], [-4.117, 5.516], [-4.389, 5.633], [-4.681, 5.731], [-4.907, 5.539], [-5.125, 5.338], [-5.063, 5.037], [-4.98, 4.752], [-4.874, 4.487], [-4.745, 4.244], [-4.585, 4.035], [-3.941, 3.468], [-4.321, 2.982], [-4.64, 2.455], [-5.399, 2.857], [-5.651, 2.932], [-5.923, 2.967], [-6.209, 2.971], [-6.505, 2.948], [-6.808, 2.9], [-6.919, 2.624], [-7.019, 2.345], [-6.824, 2.107], [-6.618, 1.893], [-6.401, 1.707], [-6.174, 1.552], [-5.935, 1.442], [-5.102, 1.239], [-5.212, 0.633], [-5.25, 0.018], [-6.108, 0.021], [-6.366, -0.03], [-6.624, -0.126], [-6.878, -0.255], [-7.13, -0.412], [-7.376, -0.597], [-7.346, -0.892], [-7.304, -1.186], [-7.021, -1.306], [-6.74, -1.399], [-6.461, -1.463], [-6.189, -1.495], [-5.926, -1.482], [-5.093, -1.274], [-4.909, -1.862], [-4.657, -2.424], [-5.418, -2.82], [-5.623, -2.985], [-5.806, -3.19], [-5.972, -3.422], [-6.121, -3.679], [-6.254, -3.956], [-6.09, -4.204], [-5.917, -4.445], [-5.61, -4.419], [-5.318, -4.371], [-5.041, -4.298], [-4.785, -4.199], [-4.558, -4.066], [-3.918, -3.495], [-3.481, -3.93], [-2.997, -4.311], [-3.487, -5.015], [-3.592, -5.256], [-3.659, -5.523], [-3.698, -5.806], [-3.711, -6.102], [-3.699, -6.409], [-3.439, -6.552], [-3.173, -6.685], [-2.914, -6.52], [-2.677, -6.341], [-2.466, -6.149], [-2.285, -5.942], [-2.147, -5.718], [-1.845, -4.915], [-1.256, -5.097]], 19.3);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2QVRRitzel_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2QVRRitzel_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(58.05, -5.9, 36) * millimeter, "topCenter" : vector(51.3, -5.9, 36) * millimeter, "radius" : 2.1 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(52.9, -5.9, 36) * millimeter, "topCenter" : vector(51.3, -5.9, 36) * millimeter, "radius" : 2.5 * millimeter });
    pgOp(context, C1 + "o2", vector(60, -3.99, 36) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[-2.25, -1.581], [-2.071, -1.809], [-1.869, -2.017], [-1.647, -2.202], [-1.406, -2.363], [-1.15, -2.498], [-0.881, -2.605], [-0.602, -2.683], [-0.316, -2.732], [-0.027, -2.75], [0.262, -2.737], [0.549, -2.695], [0.829, -2.622], [1.1, -2.52], [1.359, -2.39], [1.603, -2.234], [1.829, -2.053], [2.035, -1.849], [2.218, -1.625], [2.377, -1.383], [2.509, -1.125], [2.614, -0.855], [2.689, -0.575], [2.735, -0.289], [2.75, 0], [2.735, 0.289], [2.689, 0.575], [2.614, 0.855], [2.509, 1.125], [2.377, 1.383], [2.218, 1.625], [2.035, 1.849], [1.829, 2.053], [1.603, 2.234], [1.359, 2.39], [1.1, 2.52], [0.829, 2.622], [0.549, 2.695], [0.262, 2.737], [-0.027, 2.75], [-0.316, 2.732], [-0.602, 2.683], [-0.881, 2.605], [-1.15, 2.498], [-1.406, 2.363], [-1.647, 2.202], [-1.869, 2.017], [-2.071, 1.809], [-2.25, 1.581]], 12.81);
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(60, 4.5, 36) * millimeter, "topCenter" : vector(60, -4, 36) * millimeter, "radius" : 2.9 * millimeter });
    coneOp(context, C1 + "o4", vector(60, 3.51, 36) * millimeter, vector(60, 2.9, 36) * millimeter, 3.5, 2.9);
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2QVRRitzel_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "p2QVRRitzel_a2";
    fCuboid(context, A2 + "s0", { "corner1" : vector(56.95, -5.2, 32.95) * millimeter, "corner2" : vector(58.2, -5, 39.05) * millimeter });
    fCuboid(context, A2 + "s1", { "corner1" : vector(56.95, -10.5, 32.95) * millimeter, "corner2" : vector(58.2, -10.3, 39.05) * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "p2QVRRitzel_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), "QV R: QV-Getriebe Ritzel 13 Zaehne, Modul 1 (NEMA-Welle, 2 Quetschstege, M5-Madenschraube, v2 Zaehne durchgehend, langer Schaft)", color(0.93, 0.55, 0.2));
}

function p2_p2QVRGetriebeplatte(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2QVRGetriebeplatte_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(15, 4, 13.5) * millimeter, "corner2" : vector(105, 8, 82) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(60, 4.01, 62) * millimeter, "topCenter" : vector(60, 1, 62) * millimeter, "radius" : 11 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(20, 4.01, 47) * millimeter, "topCenter" : vector(20, -20, 47) * millimeter, "radius" : 4.5 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(20, 4.01, 77) * millimeter, "topCenter" : vector(20, -20, 77) * millimeter, "radius" : 4.5 * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(100, 4.01, 47) * millimeter, "topCenter" : vector(100, -20, 47) * millimeter, "radius" : 4.5 * millimeter });
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(100, 4.01, 77) * millimeter, "topCenter" : vector(100, -20, 77) * millimeter, "radius" : 4.5 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2QVRGetriebeplatte_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2QVRGetriebeplatte_c1";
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
    cutAll(context, id + "p2QVRGetriebeplatte_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV R: QV-Getriebe Getriebeplatte (Motor, Wellenlager, 4 Pfosten an den Rahmen)", color(0.93, 0.55, 0.2));
}

function p2_p2QVRL6203H(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2QVRL6203H_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(63.5, -29, 62) * millimeter, "topCenter" : vector(63.5, -41, 62) * millimeter, "radius" : 20 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2QVRL6203H_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2QVRL6203H_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(63.5, -28, 62) * millimeter, "topCenter" : vector(63.5, -42, 62) * millimeter, "radius" : 8.5 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2QVRL6203H_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV R: Lager 6203 hinten (Dummy)", color(0.65, 0.67, 0.7));
}

function p2_p2QVRL6203V(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2QVRL6203V_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(63.5, -41, 62) * millimeter, "topCenter" : vector(63.5, -53, 62) * millimeter, "radius" : 20 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2QVRL6203V_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2QVRL6203V_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(63.5, -40, 62) * millimeter, "topCenter" : vector(63.5, -54, 62) * millimeter, "radius" : 8.5 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2QVRL6203V_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV R: Lager 6203 vorn (Dummy)", color(0.65, 0.67, 0.7));
}

function p2_p2QVRL6200(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2QVRL6200_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(60, -58.2, 62) * millimeter, "topCenter" : vector(60, -67.2, 62) * millimeter, "radius" : 15 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2QVRL6200_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2QVRL6200_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(60, -57.2, 62) * millimeter, "topCenter" : vector(60, -68.2, 62) * millimeter, "radius" : 5 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2QVRL6200_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV R: Lager 6200 (Dummy)", color(0.65, 0.67, 0.7));
}

function p2_p2QVRM8(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2QVRM8_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(60, -8, 62) * millimeter, "topCenter" : vector(60, -67.26, 62) * millimeter, "radius" : 4 * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(60, 2.75, 62) * millimeter, "topCenter" : vector(60, -8.01, 62) * millimeter, "radius" : 3.5 * millimeter });
    pgOp(context, A0 + "s2", vector(60, -67.25, 62) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[7.5, 0], [3.75, 6.495], [-3.75, 6.495], [-7.5, 0], [-3.75, -6.495], [3.75, -6.495]], 5.3);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2QVRM8_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV R: M8 x 70 DIN 933 (Stahlkern, Dummy)", color(0.65, 0.67, 0.7));
}

function p2_p2QVRNema(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2QVRNema_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(38.85, 8, 14.85) * millimeter, "corner2" : vector(81.15, 48, 57.15) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(52, 36, 4.85) * millimeter, "corner2" : vector(68, 48, 14.95) * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(60, 8.1, 36) * millimeter, "topCenter" : vector(60, 6, 36) * millimeter, "radius" : 11 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(60, 8, 36) * millimeter, "topCenter" : vector(60, -16, 36) * millimeter, "radius" : 2.5 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2QVRNema_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "QV R: NEMA 17 (Dummy, mit Stecker und Kabelbogen nach unten)", color(0.3, 0.3, 0.32));
}

function p2_p2RiegelUR(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2RiegelUR_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(10, -20, 2.4) * millimeter, "corner2" : vector(110, -14, 40) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(10, -62, 2.4) * millimeter, "corner2" : vector(110, -19.99, 7.4) * millimeter });
    pgOp(context, A0 + "s2", vector(10, 0, 0) * millimeter, vector(0, 1, 0), vector(0, 0, 1), [[-14.01, 2.4], [16, 2.4], [-14.01, 38]], 4.5);
    pgOp(context, A0 + "s3", vector(105.5, 0, 0) * millimeter, vector(0, 1, 0), vector(0, 0, 1), [[-14.01, 2.4], [16, 2.4], [-14.01, 38]], 4.5);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2RiegelUR_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2RiegelUR_c1";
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
    cutAll(context, id + "p2RiegelUR_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Riegel unten R (mit Fuß)", color(0.78, 0.8, 0.82));
}

function p2_p2RiegelOR(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2RiegelOR_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(10, -20, 84) * millimeter, "corner2" : vector(110, -14, 106) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2RiegelOR_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2RiegelOR_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(60, -21, 62) * millimeter, "topCenter" : vector(60, -13, 62) * millimeter, "radius" : 37.5 * millimeter });
    pgOp(context, C1 + "o1", vector(0, -13, 0) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[105.5, 77], [105.394, 78.073], [105.081, 79.105], [104.573, 80.056], [103.889, 80.889], [103.056, 81.573], [102.105, 82.081], [101.073, 82.394], [100, 82.5], [20, 82.5], [18.927, 82.394], [17.895, 82.081], [16.944, 81.573], [16.111, 80.889], [15.427, 80.056], [14.919, 79.105], [14.606, 78.073], [14.5, 77], [14.5, 47], [14.606, 45.927], [14.919, 44.895], [15.427, 43.944], [16.111, 43.111], [16.944, 42.427], [17.895, 41.919], [18.927, 41.606], [20, 41.5], [100, 41.5], [101.073, 41.606], [102.105, 41.919], [103.056, 42.427], [103.889, 43.111], [104.573, 43.944], [105.081, 44.895], [105.394, 45.927], [105.5, 47]], 8);
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(34, -21, 95.5) * millimeter, "topCenter" : vector(34, -13, 95.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(86, -21, 95.5) * millimeter, "topCenter" : vector(86, -13, 95.5) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2RiegelOR_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Riegel oben R (am QV verschraubt)", color(0.78, 0.8, 0.82));
}

function p2_p2OCSHalterMix(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2OCSHalterMix_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-85.25, -151.2, 8) * millimeter, "corner2" : vector(-0.25, -147.2, 36.9) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-80.55, -147.21, 31.4) * millimeter, "topCenter" : vector(-80.55, -123.2, 31.4) * millimeter, "radius" : 2.5 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-80.75, -147.21, 15) * millimeter, "topCenter" : vector(-80.75, -123.2, 15) * millimeter, "radius" : 2.5 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(-12.25, -147.21, 31.4) * millimeter, "topCenter" : vector(-12.25, -123.2, 31.4) * millimeter, "radius" : 2.5 * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(-8.75, -147.21, 15) * millimeter, "topCenter" : vector(-8.75, -123.2, 15) * millimeter, "radius" : 2.5 * millimeter });
    fCuboid(context, A0 + "s5", { "corner1" : vector(-80.55, -147.21, 28.9) * millimeter, "corner2" : vector(-72.55, -123.2, 33.9) * millimeter });
    fCuboid(context, A0 + "s6", { "corner1" : vector(-80.75, -147.21, 12.5) * millimeter, "corner2" : vector(-72.75, -123.2, 17.5) * millimeter });
    fCuboid(context, A0 + "s7", { "corner1" : vector(-20.25, -147.21, 28.9) * millimeter, "corner2" : vector(-12.25, -123.2, 33.9) * millimeter });
    fCuboid(context, A0 + "s8", { "corner1" : vector(-16.75, -147.21, 12.5) * millimeter, "corner2" : vector(-8.75, -123.2, 17.5) * millimeter });
    fCylinder(context, A0 + "s9", { "bottomCenter" : vector(-80.55, -123.21, 31.4) * millimeter, "topCenter" : vector(-80.55, -120.5, 31.4) * millimeter, "radius" : 1.3 * millimeter });
    coneOp(context, A0 + "s10", vector(-80.55, -120.51, 31.4) * millimeter, vector(-80.55, -119.7, 31.4) * millimeter, 1.3, 0.8);
    fCuboid(context, A0 + "s11", { "corner1" : vector(-65, -147.21, 34.7) * millimeter, "corner2" : vector(-55, -120.5, 36.9) * millimeter });
    fCylinder(context, A0 + "s12", { "bottomCenter" : vector(-55, -120.5, 35.1) * millimeter, "topCenter" : vector(-65, -120.5, 35.1) * millimeter, "radius" : 1.2 * millimeter });
    fCuboid(context, A0 + "s13", { "corner1" : vector(-65, -147.21, 10.5) * millimeter, "corner2" : vector(-55, -120.5, 12.7) * millimeter });
    fCylinder(context, A0 + "s14", { "bottomCenter" : vector(-55, -120.5, 12.5) * millimeter, "topCenter" : vector(-65, -120.5, 12.5) * millimeter, "radius" : 1.2 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2OCSHalterMix_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2OCSHalterMix_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-29.75, -146.2, 32.5) * millimeter, "topCenter" : vector(-29.75, -152.2, 32.5) * millimeter, "radius" : 3.75 * millimeter });
    fCuboid(context, C1 + "o1", { "corner1" : vector(-33.5, -152.2, 32.5) * millimeter, "corner2" : vector(-26, -146.2, 37.9) * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(-49.75, -146.2, 32.5) * millimeter, "topCenter" : vector(-49.75, -152.2, 32.5) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(-19.75, -146.2, 12.5) * millimeter, "topCenter" : vector(-19.75, -152.2, 12.5) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2OCSHalterMix_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "OCS Mix: Dev-Wand Steckhalter OCS mix", color(0.78, 0.8, 0.82));
}

function p2_p2OCSMix(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2OCSMix_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-105, -123.2, 12.7) * millimeter, "corner2" : vector(15.5, -121.7, 34.5) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(-105, -135.21, 18.4) * millimeter, "corner2" : vector(15.5, -123.19, 28.8) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(-48, -135.71, 12.7) * millimeter, "corner2" : vector(-41.5, -123.19, 34.5) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2OCSMix_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2OCSMix_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-101.5, -124.2, 32.1) * millimeter, "topCenter" : vector(-101.5, -120.7, 32.1) * millimeter, "radius" : 1.75 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(-80.55, -124.2, 31.4) * millimeter, "topCenter" : vector(-80.55, -120.7, 31.4) * millimeter, "radius" : 1.75 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(-80.75, -124.2, 15) * millimeter, "topCenter" : vector(-80.75, -120.7, 15) * millimeter, "radius" : 1.75 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(-12.25, -124.2, 31.4) * millimeter, "topCenter" : vector(-12.25, -120.7, 31.4) * millimeter, "radius" : 1.75 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(-8.75, -124.2, 15) * millimeter, "topCenter" : vector(-8.75, -120.7, 15) * millimeter, "radius" : 1.75 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2OCSMix_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "p2OCSMix_a2";
    fCuboid(context, A2 + "s0", { "corner1" : vector(-99.2, -121.71, 28.8) * millimeter, "corner2" : vector(-88, -115.69, 34.5) * millimeter });
    fCuboid(context, A2 + "s1", { "corner1" : vector(-0.9, -121.71, 28.8) * millimeter, "corner2" : vector(7.8, -115.69, 34.5) * millimeter });
    fCuboid(context, A2 + "s2", { "corner1" : vector(-34.6, -121.71, 12.5) * millimeter, "corner2" : vector(-24, -115.69, 17.3) * millimeter });
    fCylinder(context, A2 + "s3", { "bottomCenter" : vector(-85.75, -129.2, 23.6) * millimeter, "topCenter" : vector(-85.75, -129.2, 42) * millimeter, "radius" : 2.75 * millimeter });
    fCylinder(context, A2 + "s4", { "bottomCenter" : vector(-3.75, -129.2, 23.6) * millimeter, "topCenter" : vector(-3.75, -129.2, 42) * millimeter, "radius" : 2.75 * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "p2OCSMix_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), "OCS Mix: OCS mix 3F 3.0 (Dummy)", color(0.55, 0.75, 0.92));
}

function p2_p2OCSHalterHi(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2OCSHalterHi_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-110.25, -83.5, 8) * millimeter, "corner2" : vector(-25.25, -79.5, 34.8) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-29.95, -83.49, 29.3) * millimeter, "topCenter" : vector(-29.95, -107.5, 29.3) * millimeter, "radius" : 2.5 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-29.75, -83.49, 12.9) * millimeter, "topCenter" : vector(-29.75, -107.5, 12.9) * millimeter, "radius" : 2.5 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(-98.25, -83.49, 29.3) * millimeter, "topCenter" : vector(-98.25, -107.5, 29.3) * millimeter, "radius" : 2.5 * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(-101.75, -83.49, 12.9) * millimeter, "topCenter" : vector(-101.75, -107.5, 12.9) * millimeter, "radius" : 2.5 * millimeter });
    fCuboid(context, A0 + "s5", { "corner1" : vector(-37.95, -107.5, 26.8) * millimeter, "corner2" : vector(-29.95, -83.49, 31.8) * millimeter });
    fCuboid(context, A0 + "s6", { "corner1" : vector(-37.75, -107.5, 10.4) * millimeter, "corner2" : vector(-29.75, -83.49, 15.4) * millimeter });
    fCuboid(context, A0 + "s7", { "corner1" : vector(-98.25, -107.5, 26.8) * millimeter, "corner2" : vector(-90.25, -83.49, 31.8) * millimeter });
    fCuboid(context, A0 + "s8", { "corner1" : vector(-101.75, -107.5, 10.4) * millimeter, "corner2" : vector(-93.75, -83.49, 15.4) * millimeter });
    fCylinder(context, A0 + "s9", { "bottomCenter" : vector(-29.95, -107.49, 29.3) * millimeter, "topCenter" : vector(-29.95, -110.2, 29.3) * millimeter, "radius" : 1.3 * millimeter });
    coneOp(context, A0 + "s10", vector(-29.95, -110.19, 29.3) * millimeter, vector(-29.95, -111, 29.3) * millimeter, 1.3, 0.8);
    fCuboid(context, A0 + "s11", { "corner1" : vector(-55.5, -110.2, 32.6) * millimeter, "corner2" : vector(-45.5, -83.49, 34.8) * millimeter });
    fCylinder(context, A0 + "s12", { "bottomCenter" : vector(-55.5, -110.2, 33) * millimeter, "topCenter" : vector(-45.5, -110.2, 33) * millimeter, "radius" : 1.2 * millimeter });
    fCuboid(context, A0 + "s13", { "corner1" : vector(-55.5, -110.2, 8.4) * millimeter, "corner2" : vector(-45.5, -83.49, 10.6) * millimeter });
    fCylinder(context, A0 + "s14", { "bottomCenter" : vector(-55.5, -110.2, 10.4) * millimeter, "topCenter" : vector(-45.5, -110.2, 10.4) * millimeter, "radius" : 1.2 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2OCSHalterHi_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2OCSHalterHi_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-82.25, -84.5, 23.4) * millimeter, "topCenter" : vector(-82.25, -78.5, 23.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(-42.25, -84.5, 23.4) * millimeter, "topCenter" : vector(-42.25, -78.5, 23.4) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2OCSHalterHi_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "OCS Hi: Dev-Wand Steckhalter OCS hi", color(0.78, 0.8, 0.82));
}

function p2_p2OCSHi(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2OCSHi_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-126, -109, 10.6) * millimeter, "corner2" : vector(-5.5, -107.5, 32.4) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(-126, -107.51, 16.3) * millimeter, "corner2" : vector(-5.5, -95.49, 26.7) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(-69, -107.51, 10.6) * millimeter, "corner2" : vector(-62.5, -94.99, 32.4) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2OCSHi_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2OCSHi_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-9, -106.5, 30) * millimeter, "topCenter" : vector(-9, -110, 30) * millimeter, "radius" : 1.75 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(-29.95, -106.5, 29.3) * millimeter, "topCenter" : vector(-29.95, -110, 29.3) * millimeter, "radius" : 1.75 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(-29.75, -106.5, 12.9) * millimeter, "topCenter" : vector(-29.75, -110, 12.9) * millimeter, "radius" : 1.75 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(-98.25, -106.5, 29.3) * millimeter, "topCenter" : vector(-98.25, -110, 29.3) * millimeter, "radius" : 1.75 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(-101.75, -106.5, 12.9) * millimeter, "topCenter" : vector(-101.75, -110, 12.9) * millimeter, "radius" : 1.75 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2OCSHi_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "p2OCSHi_a2";
    fCuboid(context, A2 + "s0", { "corner1" : vector(-22.5, -115.01, 26.7) * millimeter, "corner2" : vector(-11.3, -108.99, 32.4) * millimeter });
    fCuboid(context, A2 + "s1", { "corner1" : vector(-118.3, -115.01, 26.7) * millimeter, "corner2" : vector(-109.6, -108.99, 32.4) * millimeter });
    fCuboid(context, A2 + "s2", { "corner1" : vector(-86.5, -115.01, 10.4) * millimeter, "corner2" : vector(-75.9, -108.99, 15.2) * millimeter });
    fCylinder(context, A2 + "s3", { "bottomCenter" : vector(-24.75, -101.5, 21.5) * millimeter, "topCenter" : vector(-24.75, -101.5, 39.9) * millimeter, "radius" : 2.75 * millimeter });
    fCylinder(context, A2 + "s4", { "bottomCenter" : vector(-106.75, -101.5, 21.5) * millimeter, "topCenter" : vector(-106.75, -101.5, 39.9) * millimeter, "radius" : 2.75 * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "p2OCSHi_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), "OCS Hi: OCS hi 3F 3.0 (Dummy)", color(0.55, 0.75, 0.92));
}

function p2_p2OCSHalterLo(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2OCSHalterLo_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(3, -83.5, 8.35) * millimeter, "corner2" : vector(82, -79.5, 33.75) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(6.6, -83.49, 30) * millimeter, "topCenter" : vector(6.6, -93.2, 30) * millimeter, "radius" : 3.5 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(6.6, -83.49, 11.5) * millimeter, "topCenter" : vector(6.6, -93.2, 11.5) * millimeter, "radius" : 3.5 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(78.6, -83.49, 30) * millimeter, "topCenter" : vector(78.6, -93.2, 30) * millimeter, "radius" : 3.5 * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(78.6, -83.49, 11.5) * millimeter, "topCenter" : vector(78.6, -93.2, 11.5) * millimeter, "radius" : 3.5 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2OCSHalterLo_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2OCSHalterLo_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(6.6, -78.5, 30) * millimeter, "topCenter" : vector(6.6, -94.2, 30) * millimeter, "radius" : 1.2 * millimeter });
    fCuboid(context, C1 + "o1", { "corner1" : vector(4.5, -92, 30) * millimeter, "corner2" : vector(8.7, -90.1, 36) * millimeter });
    pgOp(context, C1 + "o2", vector(6.6, -78.5, 30) * millimeter, vector(0, 0, 1), vector(-1, 0, 0), [[2.425, 0], [1.212, 2.1], [-1.212, 2.1], [-2.425, 0], [-1.212, -2.1], [1.212, -2.1]], 4);
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(6.6, -78.5, 11.5) * millimeter, "topCenter" : vector(6.6, -94.2, 11.5) * millimeter, "radius" : 1.2 * millimeter });
    fCuboid(context, C1 + "o4", { "corner1" : vector(4.5, -92, 5.5) * millimeter, "corner2" : vector(8.7, -90.1, 11.5) * millimeter });
    pgOp(context, C1 + "o5", vector(6.6, -78.5, 11.5) * millimeter, vector(0, 0, 1), vector(-1, 0, 0), [[2.425, 0], [1.212, 2.1], [-1.212, 2.1], [-2.425, 0], [-1.212, -2.1], [1.212, -2.1]], 4);
    fCylinder(context, C1 + "o6", { "bottomCenter" : vector(78.6, -78.5, 30) * millimeter, "topCenter" : vector(78.6, -94.2, 30) * millimeter, "radius" : 1.2 * millimeter });
    fCuboid(context, C1 + "o7", { "corner1" : vector(76.5, -92, 30) * millimeter, "corner2" : vector(80.7, -90.1, 36) * millimeter });
    pgOp(context, C1 + "o8", vector(78.6, -78.5, 30) * millimeter, vector(0, 0, 1), vector(-1, 0, 0), [[2.425, 0], [1.212, 2.1], [-1.212, 2.1], [-2.425, 0], [-1.212, -2.1], [1.212, -2.1]], 4);
    fCylinder(context, C1 + "o9", { "bottomCenter" : vector(78.6, -78.5, 11.5) * millimeter, "topCenter" : vector(78.6, -94.2, 11.5) * millimeter, "radius" : 1.2 * millimeter });
    fCuboid(context, C1 + "o10", { "corner1" : vector(76.5, -92, 5.5) * millimeter, "corner2" : vector(80.7, -90.1, 11.5) * millimeter });
    pgOp(context, C1 + "o11", vector(78.6, -78.5, 11.5) * millimeter, vector(0, 0, 1), vector(-1, 0, 0), [[2.425, 0], [1.212, 2.1], [-1.212, 2.1], [-2.425, 0], [-1.212, -2.1], [1.212, -2.1]], 4);
    fCylinder(context, C1 + "o12", { "bottomCenter" : vector(72, -84.5, 22.75) * millimeter, "topCenter" : vector(72, -78.5, 22.75) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o13", { "bottomCenter" : vector(42, -84.5, 22.75) * millimeter, "topCenter" : vector(42, -78.5, 22.75) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2OCSHalterLo_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "OCS Lo: Dev-Wand Steckhalter OCS lo", color(0.78, 0.8, 0.82));
}

function p2_p2OCSLo(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2OCSLo_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(3, -94.8, 8.75) * millimeter, "corner2" : vector(82, -93.2, 32.75) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(3, -108.21, 14.05) * millimeter, "corner2" : vector(82, -94.79, 27.45) * millimeter });
    fCuboid(context, A0 + "s2", { "corner1" : vector(37, -112.21, 8.75) * millimeter, "corner2" : vector(49, -94.79, 32.75) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2OCSLo_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2OCSLo_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(6.6, -92.2, 30) * millimeter, "topCenter" : vector(6.6, -95.8, 30) * millimeter, "radius" : 1.75 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(6.6, -92.2, 11.5) * millimeter, "topCenter" : vector(6.6, -95.8, 11.5) * millimeter, "radius" : 1.75 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(78.6, -92.2, 30) * millimeter, "topCenter" : vector(78.6, -95.8, 30) * millimeter, "radius" : 1.75 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(78.6, -92.2, 11.5) * millimeter, "topCenter" : vector(78.6, -95.8, 11.5) * millimeter, "radius" : 1.75 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2OCSLo_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "p2OCSLo_a2";
    fCuboid(context, A2 + "s0", { "corner1" : vector(23, -93.21, 8.75) * millimeter, "corner2" : vector(33, -87.19, 14.75) * millimeter });
    fCylinder(context, A2 + "s1", { "bottomCenter" : vector(24.5, -101.5, 20.75) * millimeter, "topCenter" : vector(24.5, -101.5, 38.25) * millimeter, "radius" : 2.75 * millimeter });
    fCylinder(context, A2 + "s2", { "bottomCenter" : vector(63, -101.5, 20.75) * millimeter, "topCenter" : vector(63, -101.5, 38.25) * millimeter, "radius" : 2.75 * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "p2OCSLo_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), "OCS Lo: OCS lo 3FRL 2.0 (Dummy)", color(0.55, 0.75, 0.92));
}

function p2_p2Traeger(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2Traeger_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-128, -79.5, 2.4) * millimeter, "corner2" : vector(84, -76.5, 56) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(-128, -76.51, 2.4) * millimeter, "corner2" : vector(84, -67.5, 6.4) * millimeter });
    pgOp(context, A0 + "s2", vector(-92, 0, 0) * millimeter, vector(0, 1, 0), vector(0, 0, 1), [[-76.51, 6.39], [-67.5, 6.39], [-76.51, 30]], 4);
    pgOp(context, A0 + "s3", vector(-42, 0, 0) * millimeter, vector(0, 1, 0), vector(0, 0, 1), [[-76.51, 6.39], [-67.5, 6.39], [-76.51, 30]], 4);
    pgOp(context, A0 + "s4", vector(38, 0, 0) * millimeter, vector(0, 1, 0), vector(0, 0, 1), [[-76.51, 6.39], [-67.5, 6.39], [-76.51, 30]], 4);
    fCuboid(context, A0 + "s5", { "corner1" : vector(-65, -121.3, 50) * millimeter, "corner2" : vector(-55, -79.49, 56) * millimeter });
    fCuboid(context, A0 + "s6", { "corner1" : vector(40, -121.3, 50) * millimeter, "corner2" : vector(50, -79.49, 56) * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2Traeger_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2Traeger_c1";
    fCuboid(context, C1 + "o0", { "corner1" : vector(-3.5, -80.5, 1.4) * millimeter, "corner2" : vector(9.5, -66.5, 5.2) * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(-105, -75, 1.4) * millimeter, "topCenter" : vector(-105, -75, 7.4) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(-55, -75, 1.4) * millimeter, "topCenter" : vector(-55, -75, 7.4) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(25, -75, 1.4) * millimeter, "topCenter" : vector(25, -75, 7.4) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(65, -75, 1.4) * millimeter, "topCenter" : vector(65, -75, 7.4) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o5", { "bottomCenter" : vector(-82.25, -80.5, 23.4) * millimeter, "topCenter" : vector(-82.25, -75.5, 23.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o6", { "bottomCenter" : vector(-42.25, -80.5, 23.4) * millimeter, "topCenter" : vector(-42.25, -75.5, 23.4) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o7", { "bottomCenter" : vector(72, -80.5, 22.75) * millimeter, "topCenter" : vector(72, -75.5, 22.75) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o8", { "bottomCenter" : vector(42, -80.5, 22.75) * millimeter, "topCenter" : vector(42, -75.5, 22.75) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o9", { "bottomCenter" : vector(-60, -115.3, 49) * millimeter, "topCenter" : vector(-60, -115.3, 57) * millimeter, "radius" : 1.3 * millimeter });
    fCylinder(context, C1 + "o10", { "bottomCenter" : vector(45, -115.3, 49) * millimeter, "topCenter" : vector(45, -115.3, 57) * millimeter, "radius" : 1.3 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2Traeger_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "OCS-Träger hi + lo mit Armen für den Sammler (neu)", color(0.78, 0.8, 0.82));
}

function p2_p2Sammler(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2Sammler_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-112.75, -121.3, 56) * millimeter, "corner2" : vector(69, -109.3, 66) * millimeter });
    fCuboid(context, A0 + "s1", { "corner1" : vector(-112.75, -121.3, 56) * millimeter, "corner2" : vector(-100.75, -95.5, 66) * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-106.75, -101.5, 56) * millimeter, "topCenter" : vector(-106.75, -101.5, 44) * millimeter, "radius" : 4 * millimeter });
    fCuboid(context, A0 + "s3", { "corner1" : vector(57, -121.3, 56) * millimeter, "corner2" : vector(69, -95.5, 66) * millimeter });
    fCylinder(context, A0 + "s4", { "bottomCenter" : vector(63, -101.5, 56) * millimeter, "topCenter" : vector(63, -101.5, 44) * millimeter, "radius" : 4 * millimeter });
    fCuboid(context, A0 + "s5", { "corner1" : vector(-91.75, -135.2, 56) * millimeter, "corner2" : vector(-79.75, -109.3, 66) * millimeter });
    fCylinder(context, A0 + "s6", { "bottomCenter" : vector(-85.75, -129.2, 56) * millimeter, "topCenter" : vector(-85.75, -129.2, 44) * millimeter, "radius" : 4 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2Sammler_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2Sammler_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-60, -115.3, 55) * millimeter, "topCenter" : vector(-60, -115.3, 67) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(45, -115.3, 55) * millimeter, "topCenter" : vector(45, -115.3, 67) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2Sammler_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Sammler hi + lo -> Mix (ersetzt T-Stück, 6/12)", color(0.55, 0.55, 0.85));
}

function p2_p2SchlauchSteigleitungHi(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2SchlauchSteigleitungHi_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-7.5, -56, 44.5) * millimeter, "topCenter" : vector(-7.5, -56, 60.6) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Körper Stufe 1";
    const A1 = id + "p2SchlauchSteigleitungHi_a1";
    fCylinder(context, A1 + "s0", { "bottomCenter" : vector(-7.489, -55.971, 59.401) * millimeter, "topCenter" : vector(-7.558, -56.152, 63.108) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 1";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u1", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY)]));
    prog[] = "Körper Stufe 2";
    const A2 = id + "p2SchlauchSteigleitungHi_a2";
    fCylinder(context, A2 + "s0", { "bottomCenter" : vector(-7.513, -56.035, 61.916) * millimeter, "topCenter" : vector(-7.719, -56.578, 65.582) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Körper Stufe 3";
    const A3 = id + "p2SchlauchSteigleitungHi_a3";
    fCylinder(context, A3 + "s0", { "bottomCenter" : vector(-7.631, -56.345, 64.41) * millimeter, "topCenter" : vector(-7.971, -57.244, 67.996) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 3";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u3", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY)]));
    prog[] = "Körper Stufe 4";
    const A4 = id + "p2SchlauchSteigleitungHi_a4";
    fCylinder(context, A4 + "s0", { "bottomCenter" : vector(-7.84, -56.897, 66.856) * millimeter, "topCenter" : vector(-8.312, -58.141, 70.322) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 4";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u4", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]));
    prog[] = "Körper Stufe 5";
    const A5 = id + "p2SchlauchSteigleitungHi_a5";
    fCylinder(context, A5 + "s0", { "bottomCenter" : vector(-8.139, -57.685, 69.227) * millimeter, "topCenter" : vector(-8.736, -59.261, 72.535) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 5";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u5", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY)]));
    prog[] = "Körper Stufe 6";
    const A6 = id + "p2SchlauchSteigleitungHi_a6";
    fCylinder(context, A6 + "s0", { "bottomCenter" : vector(-8.524, -58.701, 71.497) * millimeter, "topCenter" : vector(-9.241, -60.591, 74.61) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 6";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u6", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY)]));
    prog[] = "Körper Stufe 7";
    const A7 = id + "p2SchlauchSteigleitungHi_a7";
    fCylinder(context, A7 + "s0", { "bottomCenter" : vector(-8.991, -59.933, 73.641) * millimeter, "topCenter" : vector(-9.819, -62.117, 76.525) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 7";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u7", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY)]));
    prog[] = "Körper Stufe 8";
    const A8 = id + "p2SchlauchSteigleitungHi_a8";
    fCylinder(context, A8 + "s0", { "bottomCenter" : vector(-9.535, -61.367, 75.635) * millimeter, "topCenter" : vector(-10.465, -63.822, 78.26) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 8";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u8", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY)]));
    prog[] = "Körper Stufe 9";
    const A9 = id + "p2SchlauchSteigleitungHi_a9";
    fCylinder(context, A9 + "s0", { "bottomCenter" : vector(-10.15, -62.989, 77.458) * millimeter, "topCenter" : vector(-11.172, -65.687, 79.794) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 9";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u9", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY)]));
    prog[] = "Körper Stufe 10";
    const A10 = id + "p2SchlauchSteigleitungHi_a10";
    fCylinder(context, A10 + "s0", { "bottomCenter" : vector(-10.829, -64.78, 79.09) * millimeter, "topCenter" : vector(-11.932, -67.691, 81.111) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 10";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u10", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY)]));
    prog[] = "Körper Stufe 11";
    const A11 = id + "p2SchlauchSteigleitungHi_a11";
    fCylinder(context, A11 + "s0", { "bottomCenter" : vector(-11.564, -66.721, 80.512) * millimeter, "topCenter" : vector(-12.737, -69.814, 82.197) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 11";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u11", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY)]));
    prog[] = "Körper Stufe 12";
    const A12 = id + "p2SchlauchSteigleitungHi_a12";
    fCylinder(context, A12 + "s0", { "bottomCenter" : vector(-12.349, -68.79, 81.71) * millimeter, "topCenter" : vector(-13.577, -72.03, 83.04) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 12";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u12", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY)]));
    prog[] = "Körper Stufe 13";
    const A13 = id + "p2SchlauchSteigleitungHi_a13";
    fCylinder(context, A13 + "s0", { "bottomCenter" : vector(-13.173, -70.965, 82.67) * millimeter, "topCenter" : vector(-14.445, -74.317, 83.631) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 13";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u13", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY)]));
    prog[] = "Körper Stufe 14";
    const A14 = id + "p2SchlauchSteigleitungHi_a14";
    fCylinder(context, A14 + "s0", { "bottomCenter" : vector(-14.029, -73.221, 83.382) * millimeter, "topCenter" : vector(-15.329, -76.65, 83.962) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 14";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u14", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY)]));
    prog[] = "Körper Stufe 15";
    const A15 = id + "p2SchlauchSteigleitungHi_a15";
    fCylinder(context, A15 + "s0", { "bottomCenter" : vector(-14.906, -75.535, 83.837) * millimeter, "topCenter" : vector(-16.22, -79.002, 84.031) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 15";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u15", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY)]));
    prog[] = "Körper Stufe 16";
    const A16 = id + "p2SchlauchSteigleitungHi_a16";
    fCylinder(context, A16 + "s0", { "bottomCenter" : vector(-15.795, -77.88, 84) * millimeter, "topCenter" : vector(-16.455, -79.62, 84) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 16";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u16", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY)]));
    prog[] = "Körper Stufe 17";
    const A17 = id + "p2SchlauchSteigleitungHi_a17";
    fCylinder(context, A17 + "s0", { "bottomCenter" : vector(-16.03, -78.498, 84.031) * millimeter, "topCenter" : vector(-17.344, -81.965, 83.837) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 17";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u17", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY)]));
    prog[] = "Körper Stufe 18";
    const A18 = id + "p2SchlauchSteigleitungHi_a18";
    fCylinder(context, A18 + "s0", { "bottomCenter" : vector(-16.921, -80.85, 83.962) * millimeter, "topCenter" : vector(-18.221, -84.279, 83.382) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 18";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u18", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY)]));
    prog[] = "Körper Stufe 19";
    const A19 = id + "p2SchlauchSteigleitungHi_a19";
    fCylinder(context, A19 + "s0", { "bottomCenter" : vector(-17.805, -83.183, 83.631) * millimeter, "topCenter" : vector(-19.077, -86.535, 82.67) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 19";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u19", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY)]));
    prog[] = "Körper Stufe 20";
    const A20 = id + "p2SchlauchSteigleitungHi_a20";
    fCylinder(context, A20 + "s0", { "bottomCenter" : vector(-18.673, -85.47, 83.04) * millimeter, "topCenter" : vector(-19.901, -88.71, 81.71) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 20";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u20", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY)]));
    prog[] = "Körper Stufe 21";
    const A21 = id + "p2SchlauchSteigleitungHi_a21";
    fCylinder(context, A21 + "s0", { "bottomCenter" : vector(-19.513, -87.686, 82.197) * millimeter, "topCenter" : vector(-20.686, -90.779, 80.512) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 21";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u21", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY)]));
    prog[] = "Körper Stufe 22";
    const A22 = id + "p2SchlauchSteigleitungHi_a22";
    fCylinder(context, A22 + "s0", { "bottomCenter" : vector(-20.318, -89.809, 81.111) * millimeter, "topCenter" : vector(-21.421, -92.72, 79.09) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 22";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u22", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY)]));
    prog[] = "Körper Stufe 23";
    const A23 = id + "p2SchlauchSteigleitungHi_a23";
    fCylinder(context, A23 + "s0", { "bottomCenter" : vector(-21.078, -91.813, 79.794) * millimeter, "topCenter" : vector(-22.1, -94.511, 77.458) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 23";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u23", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY)]));
    prog[] = "Körper Stufe 24";
    const A24 = id + "p2SchlauchSteigleitungHi_a24";
    fCylinder(context, A24 + "s0", { "bottomCenter" : vector(-21.785, -93.678, 78.26) * millimeter, "topCenter" : vector(-22.715, -96.133, 75.635) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 24";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u24", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY)]));
    prog[] = "Körper Stufe 25";
    const A25 = id + "p2SchlauchSteigleitungHi_a25";
    fCylinder(context, A25 + "s0", { "bottomCenter" : vector(-22.431, -95.383, 76.525) * millimeter, "topCenter" : vector(-23.259, -97.567, 73.641) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 25";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u25", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY)]));
    prog[] = "Körper Stufe 26";
    const A26 = id + "p2SchlauchSteigleitungHi_a26";
    fCylinder(context, A26 + "s0", { "bottomCenter" : vector(-23.009, -96.909, 74.61) * millimeter, "topCenter" : vector(-23.726, -98.799, 71.497) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 26";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u26", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY)]));
    prog[] = "Körper Stufe 27";
    const A27 = id + "p2SchlauchSteigleitungHi_a27";
    fCylinder(context, A27 + "s0", { "bottomCenter" : vector(-23.514, -98.239, 72.535) * millimeter, "topCenter" : vector(-24.111, -99.815, 69.227) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 27";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u27", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY)]));
    prog[] = "Körper Stufe 28";
    const A28 = id + "p2SchlauchSteigleitungHi_a28";
    fCylinder(context, A28 + "s0", { "bottomCenter" : vector(-23.938, -99.359, 70.322) * millimeter, "topCenter" : vector(-24.41, -100.603, 66.856) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 28";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u28", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY)]));
    prog[] = "Körper Stufe 29";
    const A29 = id + "p2SchlauchSteigleitungHi_a29";
    fCylinder(context, A29 + "s0", { "bottomCenter" : vector(-24.279, -100.256, 67.996) * millimeter, "topCenter" : vector(-24.619, -101.155, 64.41) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 29";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u29", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY)]));
    prog[] = "Körper Stufe 30";
    const A30 = id + "p2SchlauchSteigleitungHi_a30";
    fCylinder(context, A30 + "s0", { "bottomCenter" : vector(-24.531, -100.922, 65.582) * millimeter, "topCenter" : vector(-24.737, -101.465, 61.916) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 30";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u30", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY)]));
    prog[] = "Körper Stufe 31";
    const A31 = id + "p2SchlauchSteigleitungHi_a31";
    fCylinder(context, A31 + "s0", { "bottomCenter" : vector(-24.692, -101.348, 63.108) * millimeter, "topCenter" : vector(-24.761, -101.529, 59.401) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 31";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u31", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY)]));
    prog[] = "Körper Stufe 32";
    const A32 = id + "p2SchlauchSteigleitungHi_a32";
    fCylinder(context, A32 + "s0", { "bottomCenter" : vector(-24.75, -101.5, 60.6) * millimeter, "topCenter" : vector(-24.75, -101.5, 32.4) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 32";
    unionAll(context, id + "p2SchlauchSteigleitungHi_u32", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY)]), "Schlauch Steigleitung hi (6/12, R 24, 119 mm)", color(0.45, 0.68, 0.92));
}

function p2_p2SchlauchHiSammler(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2SchlauchHiSammler_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-106.75, -101.5, 32.4) * millimeter, "topCenter" : vector(-106.75, -101.5, 56) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2SchlauchHiSammler_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch hi -> Sammler (6/12, R 24, 24 mm)", color(0.45, 0.68, 0.92));
}

function p2_p2SchlauchSteigleitungLo(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2SchlauchSteigleitungLo_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(7.5, -56, 44.5) * millimeter, "topCenter" : vector(7.5, -56, 60.6) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Körper Stufe 1";
    const A1 = id + "p2SchlauchSteigleitungLo_a1";
    fCylinder(context, A1 + "s0", { "bottomCenter" : vector(7.489, -55.971, 59.401) * millimeter, "topCenter" : vector(7.557, -56.153, 63.108) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 1";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u1", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY)]));
    prog[] = "Körper Stufe 2";
    const A2 = id + "p2SchlauchSteigleitungLo_a2";
    fCylinder(context, A2 + "s0", { "bottomCenter" : vector(7.513, -56.035, 61.916) * millimeter, "topCenter" : vector(7.716, -56.579, 65.582) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Körper Stufe 3";
    const A3 = id + "p2SchlauchSteigleitungLo_a3";
    fCylinder(context, A3 + "s0", { "bottomCenter" : vector(7.629, -56.346, 64.41) * millimeter, "topCenter" : vector(7.965, -57.246, 67.996) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 3";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u3", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY)]));
    prog[] = "Körper Stufe 4";
    const A4 = id + "p2SchlauchSteigleitungLo_a4";
    fCylinder(context, A4 + "s0", { "bottomCenter" : vector(7.836, -56.899, 66.856) * millimeter, "topCenter" : vector(8.301, -58.145, 70.322) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 4";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u4", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]));
    prog[] = "Körper Stufe 5";
    const A5 = id + "p2SchlauchSteigleitungLo_a5";
    fCylinder(context, A5 + "s0", { "bottomCenter" : vector(8.131, -57.689, 69.227) * millimeter, "topCenter" : vector(8.721, -59.267, 72.535) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 5";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u5", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY)]));
    prog[] = "Körper Stufe 6";
    const A6 = id + "p2SchlauchSteigleitungLo_a6";
    fCylinder(context, A6 + "s0", { "bottomCenter" : vector(8.511, -58.706, 71.497) * millimeter, "topCenter" : vector(9.219, -60.6, 74.61) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 6";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u6", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY)]));
    prog[] = "Körper Stufe 7";
    const A7 = id + "p2SchlauchSteigleitungLo_a7";
    fCylinder(context, A7 + "s0", { "bottomCenter" : vector(8.972, -59.94, 73.641) * millimeter, "topCenter" : vector(9.79, -62.128, 76.525) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 7";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u7", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY)]));
    prog[] = "Körper Stufe 8";
    const A8 = id + "p2SchlauchSteigleitungLo_a8";
    fCylinder(context, A8 + "s0", { "bottomCenter" : vector(9.509, -61.377, 75.635) * millimeter, "topCenter" : vector(10.428, -63.836, 78.26) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 8";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u8", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY)]));
    prog[] = "Körper Stufe 9";
    const A9 = id + "p2SchlauchSteigleitungLo_a9";
    fCylinder(context, A9 + "s0", { "bottomCenter" : vector(10.116, -63.002, 77.458) * millimeter, "topCenter" : vector(11.126, -65.704, 79.794) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 9";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u9", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY)]));
    prog[] = "Körper Stufe 10";
    const A10 = id + "p2SchlauchSteigleitungLo_a10";
    fCylinder(context, A10 + "s0", { "bottomCenter" : vector(10.786, -64.796, 79.09) * millimeter, "topCenter" : vector(11.876, -67.712, 81.111) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 10";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u10", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY)]));
    prog[] = "Körper Stufe 11";
    const A11 = id + "p2SchlauchSteigleitungLo_a11";
    fCylinder(context, A11 + "s0", { "bottomCenter" : vector(11.513, -66.74, 80.512) * millimeter, "topCenter" : vector(12.67, -69.839, 82.197) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 11";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u11", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY)]));
    prog[] = "Körper Stufe 12";
    const A12 = id + "p2SchlauchSteigleitungLo_a12";
    fCylinder(context, A12 + "s0", { "bottomCenter" : vector(12.287, -68.813, 81.71) * millimeter, "topCenter" : vector(13.5, -72.059, 83.04) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 12";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u12", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY)]));
    prog[] = "Körper Stufe 13";
    const A13 = id + "p2SchlauchSteigleitungLo_a13";
    fCylinder(context, A13 + "s0", { "bottomCenter" : vector(13.101, -70.992, 82.67) * millimeter, "topCenter" : vector(14.356, -74.351, 83.631) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 13";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u13", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY)]));
    prog[] = "Körper Stufe 14";
    const A14 = id + "p2SchlauchSteigleitungLo_a14";
    fCylinder(context, A14 + "s0", { "bottomCenter" : vector(13.946, -73.253, 83.382) * millimeter, "topCenter" : vector(15.229, -76.687, 83.962) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 14";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u14", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY)]));
    prog[] = "Körper Stufe 15";
    const A15 = id + "p2SchlauchSteigleitungLo_a15";
    fCylinder(context, A15 + "s0", { "bottomCenter" : vector(14.812, -75.571, 83.837) * millimeter, "topCenter" : vector(16.11, -79.043, 84.031) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 15";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u15", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY)]));
    prog[] = "Körper Stufe 16";
    const A16 = id + "p2SchlauchSteigleitungLo_a16";
    fCylinder(context, A16 + "s0", { "bottomCenter" : vector(15.69, -77.92, 84) * millimeter, "topCenter" : vector(16.31, -79.58, 84) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 16";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u16", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY)]));
    prog[] = "Körper Stufe 17";
    const A17 = id + "p2SchlauchSteigleitungLo_a17";
    fCylinder(context, A17 + "s0", { "bottomCenter" : vector(15.89, -78.457, 84.031) * millimeter, "topCenter" : vector(17.188, -81.929, 83.837) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 17";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u17", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY)]));
    prog[] = "Körper Stufe 18";
    const A18 = id + "p2SchlauchSteigleitungLo_a18";
    fCylinder(context, A18 + "s0", { "bottomCenter" : vector(16.771, -80.813, 83.962) * millimeter, "topCenter" : vector(18.054, -84.247, 83.382) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 18";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u18", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY)]));
    prog[] = "Körper Stufe 19";
    const A19 = id + "p2SchlauchSteigleitungLo_a19";
    fCylinder(context, A19 + "s0", { "bottomCenter" : vector(17.644, -83.149, 83.631) * millimeter, "topCenter" : vector(18.899, -86.508, 82.67) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 19";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u19", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY)]));
    prog[] = "Körper Stufe 20";
    const A20 = id + "p2SchlauchSteigleitungLo_a20";
    fCylinder(context, A20 + "s0", { "bottomCenter" : vector(18.5, -85.441, 83.04) * millimeter, "topCenter" : vector(19.713, -88.687, 81.71) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 20";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u20", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY)]));
    prog[] = "Körper Stufe 21";
    const A21 = id + "p2SchlauchSteigleitungLo_a21";
    fCylinder(context, A21 + "s0", { "bottomCenter" : vector(19.33, -87.661, 82.197) * millimeter, "topCenter" : vector(20.487, -90.76, 80.512) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 21";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u21", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY)]));
    prog[] = "Körper Stufe 22";
    const A22 = id + "p2SchlauchSteigleitungLo_a22";
    fCylinder(context, A22 + "s0", { "bottomCenter" : vector(20.124, -89.788, 81.111) * millimeter, "topCenter" : vector(21.214, -92.704, 79.09) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 22";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u22", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY)]));
    prog[] = "Körper Stufe 23";
    const A23 = id + "p2SchlauchSteigleitungLo_a23";
    fCylinder(context, A23 + "s0", { "bottomCenter" : vector(20.874, -91.796, 79.794) * millimeter, "topCenter" : vector(21.884, -94.498, 77.458) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 23";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u23", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY)]));
    prog[] = "Körper Stufe 24";
    const A24 = id + "p2SchlauchSteigleitungLo_a24";
    fCylinder(context, A24 + "s0", { "bottomCenter" : vector(21.572, -93.664, 78.26) * millimeter, "topCenter" : vector(22.491, -96.123, 75.635) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 24";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u24", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY)]));
    prog[] = "Körper Stufe 25";
    const A25 = id + "p2SchlauchSteigleitungLo_a25";
    fCylinder(context, A25 + "s0", { "bottomCenter" : vector(22.21, -95.372, 76.525) * millimeter, "topCenter" : vector(23.028, -97.56, 73.641) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 25";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u25", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY)]));
    prog[] = "Körper Stufe 26";
    const A26 = id + "p2SchlauchSteigleitungLo_a26";
    fCylinder(context, A26 + "s0", { "bottomCenter" : vector(22.781, -96.9, 74.61) * millimeter, "topCenter" : vector(23.489, -98.794, 71.497) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 26";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u26", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY)]));
    prog[] = "Körper Stufe 27";
    const A27 = id + "p2SchlauchSteigleitungLo_a27";
    fCylinder(context, A27 + "s0", { "bottomCenter" : vector(23.279, -98.233, 72.535) * millimeter, "topCenter" : vector(23.869, -99.811, 69.227) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 27";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u27", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY)]));
    prog[] = "Körper Stufe 28";
    const A28 = id + "p2SchlauchSteigleitungLo_a28";
    fCylinder(context, A28 + "s0", { "bottomCenter" : vector(23.699, -99.355, 70.322) * millimeter, "topCenter" : vector(24.164, -100.601, 66.856) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 28";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u28", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY)]));
    prog[] = "Körper Stufe 29";
    const A29 = id + "p2SchlauchSteigleitungLo_a29";
    fCylinder(context, A29 + "s0", { "bottomCenter" : vector(24.035, -100.254, 67.996) * millimeter, "topCenter" : vector(24.371, -101.154, 64.41) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 29";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u29", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY)]));
    prog[] = "Körper Stufe 30";
    const A30 = id + "p2SchlauchSteigleitungLo_a30";
    fCylinder(context, A30 + "s0", { "bottomCenter" : vector(24.284, -100.921, 65.582) * millimeter, "topCenter" : vector(24.487, -101.465, 61.916) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 30";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u30", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY)]));
    prog[] = "Körper Stufe 31";
    const A31 = id + "p2SchlauchSteigleitungLo_a31";
    fCylinder(context, A31 + "s0", { "bottomCenter" : vector(24.443, -101.347, 63.108) * millimeter, "topCenter" : vector(24.511, -101.529, 59.401) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 31";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u31", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY)]));
    prog[] = "Körper Stufe 32";
    const A32 = id + "p2SchlauchSteigleitungLo_a32";
    fCylinder(context, A32 + "s0", { "bottomCenter" : vector(24.5, -101.5, 60.6) * millimeter, "topCenter" : vector(24.5, -101.5, 32.75) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 32";
    unionAll(context, id + "p2SchlauchSteigleitungLo_u32", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY)]), "Schlauch Steigleitung lo (6/12, R 24, 119 mm)", color(0.45, 0.68, 0.92));
}

function p2_p2SchlauchLoSammler(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2SchlauchLoSammler_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(63, -101.5, 32.75) * millimeter, "topCenter" : vector(63, -101.5, 56) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2SchlauchLoSammler_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch lo -> Sammler (6/12, R 24, 23 mm)", color(0.45, 0.68, 0.92));
}

function p2_p2SchlauchSammlerMix(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2SchlauchSammlerMix_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-85.75, -129.2, 56) * millimeter, "topCenter" : vector(-85.75, -129.2, 34.5) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2SchlauchSammlerMix_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch Sammler -> Mix (6/12, R 24, 22 mm)", color(0.45, 0.68, 0.92));
}

function p2_p2SchlauchMixPatient(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2SchlauchMixPatient_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-3.75, -129.2, 34.5) * millimeter, "topCenter" : vector(-3.75, -129.2, 60.6) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2SchlauchMixPatient_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Körper Stufe 1";
    const A1 = id + "p2SchlauchMixPatient_a1";
    fCylinder(context, A1 + "s0", { "bottomCenter" : vector(-3.719, -129.197, 59.401) * millimeter, "topCenter" : vector(-3.912, -129.218, 63.108) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 1";
    unionAll(context, id + "p2SchlauchMixPatient_u1", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY)]));
    prog[] = "Körper Stufe 2";
    const A2 = id + "p2SchlauchMixPatient_a2";
    fCylinder(context, A2 + "s0", { "bottomCenter" : vector(-3.787, -129.204, 61.916) * millimeter, "topCenter" : vector(-4.364, -129.269, 65.582) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "p2SchlauchMixPatient_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Körper Stufe 3";
    const A3 = id + "p2SchlauchMixPatient_a3";
    fCylinder(context, A3 + "s0", { "bottomCenter" : vector(-4.117, -129.241, 64.41) * millimeter, "topCenter" : vector(-5.072, -129.348, 67.996) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 3";
    unionAll(context, id + "p2SchlauchMixPatient_u3", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY)]));
    prog[] = "Körper Stufe 4";
    const A4 = id + "p2SchlauchMixPatient_a4";
    fCylinder(context, A4 + "s0", { "bottomCenter" : vector(-4.704, -129.307, 66.856) * millimeter, "topCenter" : vector(-6.026, -129.455, 70.322) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 4";
    unionAll(context, id + "p2SchlauchMixPatient_u4", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]));
    prog[] = "Körper Stufe 5";
    const A5 = id + "p2SchlauchMixPatient_a5";
    fCylinder(context, A5 + "s0", { "bottomCenter" : vector(-5.541, -129.401, 69.227) * millimeter, "topCenter" : vector(-7.216, -129.588, 72.535) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 5";
    unionAll(context, id + "p2SchlauchMixPatient_u5", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY)]));
    prog[] = "Körper Stufe 6";
    const A6 = id + "p2SchlauchMixPatient_a6";
    fCylinder(context, A6 + "s0", { "bottomCenter" : vector(-6.621, -129.522, 71.497) * millimeter, "topCenter" : vector(-8.63, -129.747, 74.61) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 6";
    unionAll(context, id + "p2SchlauchMixPatient_u6", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY)]));
    prog[] = "Körper Stufe 7";
    const A7 = id + "p2SchlauchMixPatient_a7";
    fCylinder(context, A7 + "s0", { "bottomCenter" : vector(-7.93, -129.668, 73.641) * millimeter, "topCenter" : vector(-10.251, -129.928, 76.525) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 7";
    unionAll(context, id + "p2SchlauchMixPatient_u7", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY)]));
    prog[] = "Körper Stufe 8";
    const A8 = id + "p2SchlauchMixPatient_a8";
    fCylinder(context, A8 + "s0", { "bottomCenter" : vector(-9.455, -129.839, 75.635) * millimeter, "topCenter" : vector(-12.063, -130.131, 78.26) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 8";
    unionAll(context, id + "p2SchlauchMixPatient_u8", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY)]));
    prog[] = "Körper Stufe 9";
    const A9 = id + "p2SchlauchMixPatient_a9";
    fCylinder(context, A9 + "s0", { "bottomCenter" : vector(-11.178, -130.032, 77.458) * millimeter, "topCenter" : vector(-14.045, -130.353, 79.794) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 9";
    unionAll(context, id + "p2SchlauchMixPatient_u9", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY)]));
    prog[] = "Körper Stufe 10";
    const A10 = id + "p2SchlauchMixPatient_a10";
    fCylinder(context, A10 + "s0", { "bottomCenter" : vector(-13.082, -130.245, 79.09) * millimeter, "topCenter" : vector(-16.175, -130.592, 81.111) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 10";
    unionAll(context, id + "p2SchlauchMixPatient_u10", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY)]));
    prog[] = "Körper Stufe 11";
    const A11 = id + "p2SchlauchMixPatient_a11";
    fCylinder(context, A11 + "s0", { "bottomCenter" : vector(-15.144, -130.477, 80.512) * millimeter, "topCenter" : vector(-18.431, -130.845, 82.197) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 11";
    unionAll(context, id + "p2SchlauchMixPatient_u11", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY)]));
    prog[] = "Körper Stufe 12";
    const A12 = id + "p2SchlauchMixPatient_a12";
    fCylinder(context, A12 + "s0", { "bottomCenter" : vector(-17.343, -130.723, 81.71) * millimeter, "topCenter" : vector(-20.787, -131.109, 83.04) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 12";
    unionAll(context, id + "p2SchlauchMixPatient_u12", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY)]));
    prog[] = "Körper Stufe 13";
    const A13 = id + "p2SchlauchMixPatient_a13";
    fCylinder(context, A13 + "s0", { "bottomCenter" : vector(-19.655, -130.982, 82.67) * millimeter, "topCenter" : vector(-23.218, -131.381, 83.631) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 13";
    unionAll(context, id + "p2SchlauchMixPatient_u13", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY)]));
    prog[] = "Körper Stufe 14";
    const A14 = id + "p2SchlauchMixPatient_a14";
    fCylinder(context, A14 + "s0", { "bottomCenter" : vector(-22.053, -131.251, 83.382) * millimeter, "topCenter" : vector(-25.697, -131.659, 83.962) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 14";
    unionAll(context, id + "p2SchlauchMixPatient_u14", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY)]));
    prog[] = "Körper Stufe 15";
    const A15 = id + "p2SchlauchMixPatient_a15";
    fCylinder(context, A15 + "s0", { "bottomCenter" : vector(-24.512, -131.526, 83.837) * millimeter, "topCenter" : vector(-28.196, -131.939, 84.031) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 15";
    unionAll(context, id + "p2SchlauchMixPatient_u15", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY)]));
    prog[] = "Körper Stufe 16";
    const A16 = id + "p2SchlauchMixPatient_a16";
    fCylinder(context, A16 + "s0", { "bottomCenter" : vector(-27.005, -131.805, 84) * millimeter, "topCenter" : vector(-94.745, -139.395, 84) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 16";
    unionAll(context, id + "p2SchlauchMixPatient_u16", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY)]));
    prog[] = "Körper Stufe 17";
    const A17 = id + "p2SchlauchMixPatient_a17";
    fCylinder(context, A17 + "s0", { "bottomCenter" : vector(-93.554, -139.261, 84.031) * millimeter, "topCenter" : vector(-97.238, -139.674, 83.837) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 17";
    unionAll(context, id + "p2SchlauchMixPatient_u17", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY)]));
    prog[] = "Körper Stufe 18";
    const A18 = id + "p2SchlauchMixPatient_a18";
    fCylinder(context, A18 + "s0", { "bottomCenter" : vector(-96.053, -139.541, 83.962) * millimeter, "topCenter" : vector(-99.697, -139.949, 83.382) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 18";
    unionAll(context, id + "p2SchlauchMixPatient_u18", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY)]));
    prog[] = "Körper Stufe 19";
    const A19 = id + "p2SchlauchMixPatient_a19";
    fCylinder(context, A19 + "s0", { "bottomCenter" : vector(-98.532, -139.819, 83.631) * millimeter, "topCenter" : vector(-102.095, -140.218, 82.67) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 19";
    unionAll(context, id + "p2SchlauchMixPatient_u19", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY)]));
    prog[] = "Körper Stufe 20";
    const A20 = id + "p2SchlauchMixPatient_a20";
    fCylinder(context, A20 + "s0", { "bottomCenter" : vector(-100.963, -140.091, 83.04) * millimeter, "topCenter" : vector(-104.407, -140.477, 81.71) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 20";
    unionAll(context, id + "p2SchlauchMixPatient_u20", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY)]));
    prog[] = "Körper Stufe 21";
    const A21 = id + "p2SchlauchMixPatient_a21";
    fCylinder(context, A21 + "s0", { "bottomCenter" : vector(-103.319, -140.355, 82.197) * millimeter, "topCenter" : vector(-106.606, -140.723, 80.512) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 21";
    unionAll(context, id + "p2SchlauchMixPatient_u21", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY)]));
    prog[] = "Körper Stufe 22";
    const A22 = id + "p2SchlauchMixPatient_a22";
    fCylinder(context, A22 + "s0", { "bottomCenter" : vector(-105.575, -140.608, 81.111) * millimeter, "topCenter" : vector(-108.668, -140.955, 79.09) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 22";
    unionAll(context, id + "p2SchlauchMixPatient_u22", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY)]));
    prog[] = "Körper Stufe 23";
    const A23 = id + "p2SchlauchMixPatient_a23";
    fCylinder(context, A23 + "s0", { "bottomCenter" : vector(-107.705, -140.847, 79.794) * millimeter, "topCenter" : vector(-110.572, -141.168, 77.458) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 23";
    unionAll(context, id + "p2SchlauchMixPatient_u23", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY)]));
    prog[] = "Körper Stufe 24";
    const A24 = id + "p2SchlauchMixPatient_a24";
    fCylinder(context, A24 + "s0", { "bottomCenter" : vector(-109.687, -141.069, 78.26) * millimeter, "topCenter" : vector(-112.295, -141.361, 75.635) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 24";
    unionAll(context, id + "p2SchlauchMixPatient_u24", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY)]));
    prog[] = "Körper Stufe 25";
    const A25 = id + "p2SchlauchMixPatient_a25";
    fCylinder(context, A25 + "s0", { "bottomCenter" : vector(-111.499, -141.272, 76.525) * millimeter, "topCenter" : vector(-113.82, -141.532, 73.641) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 25";
    unionAll(context, id + "p2SchlauchMixPatient_u25", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY)]));
    prog[] = "Körper Stufe 26";
    const A26 = id + "p2SchlauchMixPatient_a26";
    fCylinder(context, A26 + "s0", { "bottomCenter" : vector(-113.12, -141.453, 74.61) * millimeter, "topCenter" : vector(-115.129, -141.678, 71.497) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 26";
    unionAll(context, id + "p2SchlauchMixPatient_u26", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY)]));
    prog[] = "Körper Stufe 27";
    const A27 = id + "p2SchlauchMixPatient_a27";
    fCylinder(context, A27 + "s0", { "bottomCenter" : vector(-114.534, -141.612, 72.535) * millimeter, "topCenter" : vector(-116.209, -141.799, 69.227) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 27";
    unionAll(context, id + "p2SchlauchMixPatient_u27", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY)]));
    prog[] = "Körper Stufe 28";
    const A28 = id + "p2SchlauchMixPatient_a28";
    fCylinder(context, A28 + "s0", { "bottomCenter" : vector(-115.724, -141.745, 70.322) * millimeter, "topCenter" : vector(-117.046, -141.893, 66.856) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 28";
    unionAll(context, id + "p2SchlauchMixPatient_u28", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY)]));
    prog[] = "Körper Stufe 29";
    const A29 = id + "p2SchlauchMixPatient_a29";
    fCylinder(context, A29 + "s0", { "bottomCenter" : vector(-116.678, -141.852, 67.996) * millimeter, "topCenter" : vector(-117.633, -141.959, 64.41) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 29";
    unionAll(context, id + "p2SchlauchMixPatient_u29", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY)]));
    prog[] = "Körper Stufe 30";
    const A30 = id + "p2SchlauchMixPatient_a30";
    fCylinder(context, A30 + "s0", { "bottomCenter" : vector(-117.386, -141.931, 65.582) * millimeter, "topCenter" : vector(-117.963, -141.996, 61.916) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 30";
    unionAll(context, id + "p2SchlauchMixPatient_u30", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY)]));
    prog[] = "Körper Stufe 31";
    const A31 = id + "p2SchlauchMixPatient_a31";
    fCylinder(context, A31 + "s0", { "bottomCenter" : vector(-117.838, -141.982, 63.108) * millimeter, "topCenter" : vector(-118.031, -142.003, 59.401) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 31";
    unionAll(context, id + "p2SchlauchMixPatient_u31", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY)]));
    prog[] = "Körper Stufe 32";
    const A32 = id + "p2SchlauchMixPatient_a32";
    fCylinder(context, A32 + "s0", { "bottomCenter" : vector(-118, -142, 60.6) * millimeter, "topCenter" : vector(-118, -142, 42) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 32";
    unionAll(context, id + "p2SchlauchMixPatient_u32", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY)]), "Schlauch Mix -> Patient (6/12, R 24, 186 mm)", color(0.45, 0.68, 0.92));
}

function p2_p2BlendeEingangV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2BlendeEingangV8x14_a0";
    pgOp(context, A0 + "s0", vector(-101.5, 58.4, 48) * millimeter, vector(-1, 0, 0), vector(0, 0, 1), [[25, 21], [24.923, 21.78], [24.696, 22.531], [24.326, 23.222], [23.828, 23.828], [23.222, 24.326], [22.531, 24.696], [21.78, 24.923], [21, 25], [-21, 25], [-21.78, 24.923], [-22.531, 24.696], [-23.222, 24.326], [-23.828, 23.828], [-24.326, 23.222], [-24.696, 22.531], [-24.923, 21.78], [-25, 21], [-25, -21], [-24.923, -21.78], [-24.696, -22.531], [-24.326, -23.222], [-23.828, -23.828], [-23.222, -24.326], [-22.531, -24.696], [-21.78, -24.923], [-21, -25], [21, -25], [21.78, -24.923], [22.531, -24.696], [23.222, -24.326], [23.828, -23.828], [24.326, -23.222], [24.696, -22.531], [24.923, -21.78], [25, -21]], 4);
    pgOp(context, A0 + "s1", vector(-101.5, 56.2, 48) * millimeter, vector(-1, 0, 0), vector(0, 0, 1), [[14.7, 12], [14.648, 12.527], [14.494, 13.033], [14.245, 13.5], [13.909, 13.909], [13.5, 14.245], [13.033, 14.494], [12.527, 14.648], [12, 14.7], [-12, 14.7], [-12.527, 14.648], [-13.033, 14.494], [-13.5, 14.245], [-13.909, 13.909], [-14.245, 13.5], [-14.494, 13.033], [-14.648, 12.527], [-14.7, 12], [-14.7, -12], [-14.648, -12.527], [-14.494, -13.033], [-14.245, -13.5], [-13.909, -13.909], [-13.5, -14.245], [-13.033, -14.494], [-12.527, -14.648], [-12, -14.7], [12, -14.7], [12.527, -14.648], [13.033, -14.494], [13.5, -14.245], [13.909, -13.909], [14.245, -13.5], [14.494, -13.033], [14.648, -12.527], [14.7, -12]], 2.21);
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-109, 61.9, 48) * millimeter, "topCenter" : vector(-109, 74.4, 48) * millimeter, "radius" : 3.5 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(-109, 64.4, 48) * millimeter, "topCenter" : vector(-109, 64.9, 48) * millimeter, "radius" : 3.75 * millimeter });
    coneOp(context, A0 + "s4", vector(-109, 64.9, 48) * millimeter, vector(-109, 66.9, 48) * millimeter, 3.75, 3.5);
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(-109, 66.9, 48) * millimeter, "topCenter" : vector(-109, 67.4, 48) * millimeter, "radius" : 3.75 * millimeter });
    coneOp(context, A0 + "s6", vector(-109, 67.4, 48) * millimeter, vector(-109, 69.4, 48) * millimeter, 3.75, 3.5);
    fCylinder(context, A0 + "s7", { "bottomCenter" : vector(-109, 69.4, 48) * millimeter, "topCenter" : vector(-109, 69.9, 48) * millimeter, "radius" : 3.75 * millimeter });
    coneOp(context, A0 + "s8", vector(-109, 69.9, 48) * millimeter, vector(-109, 71.9, 48) * millimeter, 3.75, 3.5);
    fCylinder(context, A0 + "s9", { "bottomCenter" : vector(-109, 71.9, 48) * millimeter, "topCenter" : vector(-109, 72.4, 48) * millimeter, "radius" : 3.75 * millimeter });
    coneOp(context, A0 + "s10", vector(-109, 72.4, 48) * millimeter, vector(-109, 74.4, 48) * millimeter, 3.75, 3.5);
    fCylinder(context, A0 + "s11", { "bottomCenter" : vector(-109, 56.7, 48) * millimeter, "topCenter" : vector(-109, 42.8, 48) * millimeter, "radius" : 5 * millimeter });
    coneOp(context, A0 + "s12", vector(-109, 42.8, 48) * millimeter, vector(-109, 42.2, 48) * millimeter, 5, 4.4);
    coneOp(context, A0 + "s13", vector(-109, 56.5, 48) * millimeter, vector(-109, 54.2, 48) * millimeter, 7.3, 5);
    fCylinder(context, A0 + "s14", { "bottomCenter" : vector(-89, 61.9, 48) * millimeter, "topCenter" : vector(-89, 78.6, 48) * millimeter, "radius" : 11.25 * millimeter });
    fCylinder(context, A0 + "s15", { "bottomCenter" : vector(-89, 65.4, 48) * millimeter, "topCenter" : vector(-89, 66.2, 48) * millimeter, "radius" : 12 * millimeter });
    coneOp(context, A0 + "s16", vector(-89, 66.2, 48) * millimeter, vector(-89, 68.7, 48) * millimeter, 12, 11.25);
    fCylinder(context, A0 + "s17", { "bottomCenter" : vector(-89, 68.7, 48) * millimeter, "topCenter" : vector(-89, 69.5, 48) * millimeter, "radius" : 12 * millimeter });
    coneOp(context, A0 + "s18", vector(-89, 69.5, 48) * millimeter, vector(-89, 72, 48) * millimeter, 12, 11.25);
    fCylinder(context, A0 + "s19", { "bottomCenter" : vector(-89, 72, 48) * millimeter, "topCenter" : vector(-89, 72.8, 48) * millimeter, "radius" : 12 * millimeter });
    coneOp(context, A0 + "s20", vector(-89, 72.8, 48) * millimeter, vector(-89, 75.3, 48) * millimeter, 12, 11.25);
    fCylinder(context, A0 + "s21", { "bottomCenter" : vector(-89, 75.3, 48) * millimeter, "topCenter" : vector(-89, 76.1, 48) * millimeter, "radius" : 12 * millimeter });
    coneOp(context, A0 + "s22", vector(-89, 76.1, 48) * millimeter, vector(-89, 78.6, 48) * millimeter, 12, 11.25);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2BlendeEingangV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2BlendeEingangV8x14_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-109, 61.9, 48) * millimeter, "topCenter" : vector(-109, 41.2, 48) * millimeter, "radius" : 3.75 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(-109, 75.4, 48) * millimeter, "topCenter" : vector(-109, 61.4, 48) * millimeter, "radius" : 2.6 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(-89, 79.6, 48) * millimeter, "topCenter" : vector(-89, 61.4, 48) * millimeter, "radius" : 10.2 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(-81.5, 63.4, 28) * millimeter, "topCenter" : vector(-81.5, 57.4, 28) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(-81.5, 63.4, 68) * millimeter, "topCenter" : vector(-81.5, 57.4, 68) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o5", { "bottomCenter" : vector(-121.5, 63.4, 28) * millimeter, "topCenter" : vector(-121.5, 57.4, 28) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o6", { "bottomCenter" : vector(-121.5, 63.4, 68) * millimeter, "topCenter" : vector(-121.5, 57.4, 68) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2BlendeEingangV8x14_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "p2BlendeEingangV8x14_a2";
    fCuboid(context, A2 + "s0", { "corner1" : vector(-96, 37, 41) * millimeter, "corner2" : vector(-82, 55.7, 56) * millimeter });
    fCuboid(context, A2 + "s1", { "corner1" : vector(-96, 55, 41) * millimeter, "corner2" : vector(-87, 56.21, 56) * millimeter });
    fCylinder(context, A2 + "s2", { "bottomCenter" : vector(-89, 44, 56) * millimeter, "topCenter" : vector(-89, 44, 70) * millimeter, "radius" : 5 * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "p2BlendeEingangV8x14_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), "Doppelblende Eingang hi (O2) + lo (CPAP 22), innen 8x14, lo als Winkeltülle nach oben", color(0.35, 0.62, 0.45));
}

function p2_p2BlendeAblassV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2BlendeAblassV8x14_a0";
    pgOp(context, A0 + "s0", vector(0, 58.4, 75) * millimeter, vector(-1, 0, 0), vector(0, 0, 1), [[25, 21], [24.923, 21.78], [24.696, 22.531], [24.326, 23.222], [23.828, 23.828], [23.222, 24.326], [22.531, 24.696], [21.78, 24.923], [21, 25], [-21, 25], [-21.78, 24.923], [-22.531, 24.696], [-23.222, 24.326], [-23.828, 23.828], [-24.326, 23.222], [-24.696, 22.531], [-24.923, 21.78], [-25, 21], [-25, -21], [-24.923, -21.78], [-24.696, -22.531], [-24.326, -23.222], [-23.828, -23.828], [-23.222, -24.326], [-22.531, -24.696], [-21.78, -24.923], [-21, -25], [21, -25], [21.78, -24.923], [22.531, -24.696], [23.222, -24.326], [23.828, -23.828], [24.326, -23.222], [24.696, -22.531], [24.923, -21.78], [25, -21]], 4);
    pgOp(context, A0 + "s1", vector(0, 56.2, 75) * millimeter, vector(-1, 0, 0), vector(0, 0, 1), [[14.7, 12], [14.648, 12.527], [14.494, 13.033], [14.245, 13.5], [13.909, 13.909], [13.5, 14.245], [13.033, 14.494], [12.527, 14.648], [12, 14.7], [-12, 14.7], [-12.527, 14.648], [-13.033, 14.494], [-13.5, 14.245], [-13.909, 13.909], [-14.245, 13.5], [-14.494, 13.033], [-14.648, 12.527], [-14.7, 12], [-14.7, -12], [-14.648, -12.527], [-14.494, -13.033], [-14.245, -13.5], [-13.909, -13.909], [-13.5, -14.245], [-13.033, -14.494], [-12.527, -14.648], [-12, -14.7], [12, -14.7], [12.527, -14.648], [13.033, -14.494], [13.5, -14.245], [13.909, -13.909], [14.245, -13.5], [14.494, -13.033], [14.648, -12.527], [14.7, -12]], 2.21);
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(7.5, 61.9, 75) * millimeter, "topCenter" : vector(7.5, 75.8, 75) * millimeter, "radius" : 5 * millimeter });
    coneOp(context, A0 + "s3", vector(7.5, 75.8, 75) * millimeter, vector(7.5, 76.4, 75) * millimeter, 5, 4.4);
    coneOp(context, A0 + "s4", vector(7.5, 62.1, 75) * millimeter, vector(7.5, 64.4, 75) * millimeter, 7.3, 5);
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(7.5, 56.7, 75) * millimeter, "topCenter" : vector(7.5, 42.8, 75) * millimeter, "radius" : 5 * millimeter });
    coneOp(context, A0 + "s6", vector(7.5, 42.8, 75) * millimeter, vector(7.5, 42.2, 75) * millimeter, 5, 4.4);
    coneOp(context, A0 + "s7", vector(7.5, 56.5, 75) * millimeter, vector(7.5, 54.2, 75) * millimeter, 7.3, 5);
    fCylinder(context, A0 + "s8", { "bottomCenter" : vector(-7.5, 61.9, 75) * millimeter, "topCenter" : vector(-7.5, 75.8, 75) * millimeter, "radius" : 5 * millimeter });
    coneOp(context, A0 + "s9", vector(-7.5, 75.8, 75) * millimeter, vector(-7.5, 76.4, 75) * millimeter, 5, 4.4);
    coneOp(context, A0 + "s10", vector(-7.5, 62.1, 75) * millimeter, vector(-7.5, 64.4, 75) * millimeter, 7.3, 5);
    fCylinder(context, A0 + "s11", { "bottomCenter" : vector(-7.5, 56.7, 75) * millimeter, "topCenter" : vector(-7.5, 42.8, 75) * millimeter, "radius" : 5 * millimeter });
    coneOp(context, A0 + "s12", vector(-7.5, 42.8, 75) * millimeter, vector(-7.5, 42.2, 75) * millimeter, 5, 4.4);
    coneOp(context, A0 + "s13", vector(-7.5, 56.5, 75) * millimeter, vector(-7.5, 54.2, 75) * millimeter, 7.3, 5);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2BlendeAblassV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2BlendeAblassV8x14_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(7.5, 61.9, 75) * millimeter, "topCenter" : vector(7.5, 41.2, 75) * millimeter, "radius" : 3.75 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(7.5, 77.4, 75) * millimeter, "topCenter" : vector(7.5, 61.4, 75) * millimeter, "radius" : 3.75 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(-7.5, 61.9, 75) * millimeter, "topCenter" : vector(-7.5, 41.2, 75) * millimeter, "radius" : 3.75 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(-7.5, 77.4, 75) * millimeter, "topCenter" : vector(-7.5, 61.4, 75) * millimeter, "radius" : 3.75 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(20, 63.4, 55) * millimeter, "topCenter" : vector(20, 57.4, 55) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o5", { "bottomCenter" : vector(20, 63.4, 95) * millimeter, "topCenter" : vector(20, 57.4, 95) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o6", { "bottomCenter" : vector(-20, 63.4, 55) * millimeter, "topCenter" : vector(-20, 57.4, 55) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o7", { "bottomCenter" : vector(-20, 63.4, 95) * millimeter, "topCenter" : vector(-20, 57.4, 95) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2BlendeAblassV8x14_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Doppelblende Ablass hi + lo (innen 8x14, außen 8/14)", color(0.35, 0.62, 0.45));
}

function p2_p2BlendePatient(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2BlendePatient_a0";
    pgOp(context, A0 + "s0", vector(-118, -153.6, 30) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[25, 21], [24.923, 21.78], [24.696, 22.531], [24.326, 23.222], [23.828, 23.828], [23.222, 24.326], [22.531, 24.696], [21.78, 24.923], [21, 25], [-21, 25], [-21.78, 24.923], [-22.531, 24.696], [-23.222, 24.326], [-23.828, 23.828], [-24.326, 23.222], [-24.696, 22.531], [-24.923, 21.78], [-25, 21], [-25, -21], [-24.923, -21.78], [-24.696, -22.531], [-24.326, -23.222], [-23.828, -23.828], [-23.222, -24.326], [-22.531, -24.696], [-21.78, -24.923], [-21, -25], [21, -25], [21.78, -24.923], [22.531, -24.696], [23.222, -24.326], [23.828, -23.828], [24.326, -23.222], [24.696, -22.531], [24.923, -21.78], [25, -21]], 4);
    pgOp(context, A0 + "s1", vector(-118, -151.4, 30) * millimeter, vector(1, 0, 0), vector(0, 0, 1), [[14.7, 12], [14.648, 12.527], [14.494, 13.033], [14.245, 13.5], [13.909, 13.909], [13.5, 14.245], [13.033, 14.494], [12.527, 14.648], [12, 14.7], [-12, 14.7], [-12.527, 14.648], [-13.033, 14.494], [-13.5, 14.245], [-13.909, 13.909], [-14.245, 13.5], [-14.494, 13.033], [-14.648, 12.527], [-14.7, 12], [-14.7, -12], [-14.648, -12.527], [-14.494, -13.033], [-14.245, -13.5], [-13.909, -13.909], [-13.5, -14.245], [-13.033, -14.494], [-12.527, -14.648], [-12, -14.7], [12, -14.7], [12.527, -14.648], [13.033, -14.494], [13.5, -14.245], [13.909, -13.909], [14.245, -13.5], [14.494, -13.033], [14.648, -12.527], [14.7, -12]], 2.21);
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-118, -157.1, 30) * millimeter, "topCenter" : vector(-118, -173.8, 30) * millimeter, "radius" : 11.25 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(-118, -160.6, 30) * millimeter, "topCenter" : vector(-118, -161.4, 30) * millimeter, "radius" : 12 * millimeter });
    coneOp(context, A0 + "s4", vector(-118, -161.4, 30) * millimeter, vector(-118, -163.9, 30) * millimeter, 12, 11.25);
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(-118, -163.9, 30) * millimeter, "topCenter" : vector(-118, -164.7, 30) * millimeter, "radius" : 12 * millimeter });
    coneOp(context, A0 + "s6", vector(-118, -164.7, 30) * millimeter, vector(-118, -167.2, 30) * millimeter, 12, 11.25);
    fCylinder(context, A0 + "s7", { "bottomCenter" : vector(-118, -167.2, 30) * millimeter, "topCenter" : vector(-118, -168, 30) * millimeter, "radius" : 12 * millimeter });
    coneOp(context, A0 + "s8", vector(-118, -168, 30) * millimeter, vector(-118, -170.5, 30) * millimeter, 12, 11.25);
    fCylinder(context, A0 + "s9", { "bottomCenter" : vector(-118, -170.5, 30) * millimeter, "topCenter" : vector(-118, -171.3, 30) * millimeter, "radius" : 12 * millimeter });
    coneOp(context, A0 + "s10", vector(-118, -171.3, 30) * millimeter, vector(-118, -173.8, 30) * millimeter, 12, 11.25);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2BlendePatient_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2BlendePatient_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-118, -174.8, 30) * millimeter, "topCenter" : vector(-118, -156.6, 30) * millimeter, "radius" : 10.2 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(-138, -158.6, 10) * millimeter, "topCenter" : vector(-138, -152.6, 10) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(-138, -158.6, 50) * millimeter, "topCenter" : vector(-138, -152.6, 50) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(-98, -158.6, 10) * millimeter, "topCenter" : vector(-98, -152.6, 10) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(-98, -158.6, 50) * millimeter, "topCenter" : vector(-98, -152.6, 50) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2BlendePatient_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "p2BlendePatient_a2";
    fCuboid(context, A2 + "s0", { "corner1" : vector(-124, -151.41, 24) * millimeter, "corner2" : vector(-112, -136, 42) * millimeter });
    fCylinder(context, A2 + "s1", { "bottomCenter" : vector(-118, -142, 42) * millimeter, "topCenter" : vector(-118, -142, 54) * millimeter, "radius" : 4 * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "p2BlendePatient_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), "Blende Ausgang Patient (CPAP 22, innen Winkeltülle 6/12 nach oben)", color(0.35, 0.62, 0.45));
}

function p2_p2SplitterHiV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2SplitterHiV8x14_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-119.5, -49, 30.5) * millimeter, "corner2" : vector(-98.5, -35, 93.5) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-98.5, -42, 86.5) * millimeter, "topCenter" : vector(-84.5, -42, 86.5) * millimeter, "radius" : 5 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-98.5, -42, 37.5) * millimeter, "topCenter" : vector(-84.5, -42, 37.5) * millimeter, "radius" : 5 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(-112.5, -35, 60) * millimeter, "topCenter" : vector(-112.5, -21, 60) * millimeter, "radius" : 5 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2SplitterHiV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Splitter hi außen (8x14)", color(0.55, 0.55, 0.85));
}

function p2_p2WAblassHiV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2WAblassHiV8x14_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-21.5, -49, 68) * millimeter, "corner2" : vector(-0.5, -35, 93.5) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-21.5, -42, 86.5) * millimeter, "topCenter" : vector(-35.5, -42, 86.5) * millimeter, "radius" : 5 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-7.5, -35, 75) * millimeter, "topCenter" : vector(-7.5, -21, 75) * millimeter, "radius" : 5 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2WAblassHiV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Ablass-Winkel hi innen (8x14)", color(0.55, 0.55, 0.85));
}

function p2_p2WZufuhrHiV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2WZufuhrHiV8x14_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-21.5, -62, 30.5) * millimeter, "corner2" : vector(-0.5, -35, 44.5) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-21.5, -42, 37.5) * millimeter, "topCenter" : vector(-35.5, -42, 37.5) * millimeter, "radius" : 5 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-7.5, -56, 44.5) * millimeter, "topCenter" : vector(-7.5, -56, 56.5) * millimeter, "radius" : 4 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2WZufuhrHiV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Zufuhr-Winkel hi mit Reduzierung 8x14 -> 6/12", color(0.55, 0.55, 0.85));
}

function p2_p2SplitterLoV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2SplitterLoV8x14_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(98.5, -49, 30.5) * millimeter, "corner2" : vector(119.5, -35, 93.5) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(98.5, -42, 86.5) * millimeter, "topCenter" : vector(84.5, -42, 86.5) * millimeter, "radius" : 5 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(98.5, -42, 37.5) * millimeter, "topCenter" : vector(84.5, -42, 37.5) * millimeter, "radius" : 5 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(112.5, -35, 60) * millimeter, "topCenter" : vector(112.5, -21, 60) * millimeter, "radius" : 5 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2SplitterLoV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Splitter lo außen (8x14)", color(0.55, 0.55, 0.85));
}

function p2_p2WAblassLoV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2WAblassLoV8x14_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(0.5, -49, 68) * millimeter, "corner2" : vector(21.5, -35, 93.5) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(21.5, -42, 86.5) * millimeter, "topCenter" : vector(35.5, -42, 86.5) * millimeter, "radius" : 5 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(7.5, -35, 75) * millimeter, "topCenter" : vector(7.5, -21, 75) * millimeter, "radius" : 5 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2WAblassLoV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Ablass-Winkel lo innen (8x14)", color(0.55, 0.55, 0.85));
}

function p2_p2WZufuhrLoV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2WZufuhrLoV8x14_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(0.5, -62, 30.5) * millimeter, "corner2" : vector(21.5, -35, 44.5) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(21.5, -42, 37.5) * millimeter, "topCenter" : vector(35.5, -42, 37.5) * millimeter, "radius" : 5 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(7.5, -56, 44.5) * millimeter, "topCenter" : vector(7.5, -56, 56.5) * millimeter, "radius" : 4 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2WZufuhrLoV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Zufuhr-Winkel lo mit Reduzierung 8x14 -> 6/12", color(0.55, 0.55, 0.85));
}

function p2_p2SchlauchEingangHiV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2SchlauchEingangHiV8x14_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-109, 56.2, 48) * millimeter, "topCenter" : vector(-109, 40.255, 48) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2SchlauchEingangHiV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Körper Stufe 1";
    const A1 = id + "p2SchlauchEingangHiV8x14_a1";
    fCylinder(context, A1 + "s0", { "bottomCenter" : vector(-108.992, 41.454, 47.972) * millimeter, "topCenter" : vector(-109.044, 37.571, 48.152) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 1";
    unionAll(context, id + "p2SchlauchEingangHiV8x14_u1", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY)]));
    prog[] = "Körper Stufe 2";
    const A2 = id + "p2SchlauchEingangHiV8x14_a2";
    fCylinder(context, A2 + "s0", { "bottomCenter" : vector(-109.012, 38.764, 48.041) * millimeter, "topCenter" : vector(-109.168, 34.916, 48.577) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "p2SchlauchEingangHiV8x14_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Körper Stufe 3";
    const A3 = id + "p2SchlauchEingangHiV8x14_a3";
    fCylinder(context, A3 + "s0", { "bottomCenter" : vector(-109.104, 36.093, 48.357) * millimeter, "topCenter" : vector(-109.363, 32.316, 49.245) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 3";
    unionAll(context, id + "p2SchlauchEingangHiV8x14_u3", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY)]));
    prog[] = "Körper Stufe 4";
    const A4 = id + "p2SchlauchEingangHiV8x14_a4";
    fCylinder(context, A4 + "s0", { "bottomCenter" : vector(-109.268, 33.465, 48.918) * millimeter, "topCenter" : vector(-109.627, 29.795, 50.149) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 4";
    unionAll(context, id + "p2SchlauchEingangHiV8x14_u4", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]));
    prog[] = "Körper Stufe 5";
    const A5 = id + "p2SchlauchEingangHiV8x14_a5";
    fCylinder(context, A5 + "s0", { "bottomCenter" : vector(-109.501, 30.906, 49.718) * millimeter, "topCenter" : vector(-109.957, 27.376, 51.281) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 5";
    unionAll(context, id + "p2SchlauchEingangHiV8x14_u5", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY)]));
    prog[] = "Körper Stufe 6";
    const A6 = id + "p2SchlauchEingangHiV8x14_a6";
    fCylinder(context, A6 + "s0", { "bottomCenter" : vector(-109.809, 28.453, 50.774) * millimeter, "topCenter" : vector(-111.691, 15.547, 57.226) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 6";
    unionAll(context, id + "p2SchlauchEingangHiV8x14_u6", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY)]));
    prog[] = "Körper Stufe 7";
    const A7 = id + "p2SchlauchEingangHiV8x14_a7";
    fCylinder(context, A7 + "s0", { "bottomCenter" : vector(-111.543, 16.624, 56.719) * millimeter, "topCenter" : vector(-111.999, 13.094, 58.282) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 7";
    unionAll(context, id + "p2SchlauchEingangHiV8x14_u7", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY)]));
    prog[] = "Körper Stufe 8";
    const A8 = id + "p2SchlauchEingangHiV8x14_a8";
    fCylinder(context, A8 + "s0", { "bottomCenter" : vector(-111.873, 14.205, 57.851) * millimeter, "topCenter" : vector(-112.232, 10.535, 59.082) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 8";
    unionAll(context, id + "p2SchlauchEingangHiV8x14_u8", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY)]));
    prog[] = "Körper Stufe 9";
    const A9 = id + "p2SchlauchEingangHiV8x14_a9";
    fCylinder(context, A9 + "s0", { "bottomCenter" : vector(-112.137, 11.684, 58.755) * millimeter, "topCenter" : vector(-112.396, 7.907, 59.643) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 9";
    unionAll(context, id + "p2SchlauchEingangHiV8x14_u9", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY)]));
    prog[] = "Körper Stufe 10";
    const A10 = id + "p2SchlauchEingangHiV8x14_a10";
    fCylinder(context, A10 + "s0", { "bottomCenter" : vector(-112.332, 9.084, 59.423) * millimeter, "topCenter" : vector(-112.488, 5.236, 59.959) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 10";
    unionAll(context, id + "p2SchlauchEingangHiV8x14_u10", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY)]));
    prog[] = "Körper Stufe 11";
    const A11 = id + "p2SchlauchEingangHiV8x14_a11";
    fCylinder(context, A11 + "s0", { "bottomCenter" : vector(-112.456, 6.429, 59.848) * millimeter, "topCenter" : vector(-112.508, 2.546, 60.028) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 11";
    unionAll(context, id + "p2SchlauchEingangHiV8x14_u11", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY)]));
    prog[] = "Körper Stufe 12";
    const A12 = id + "p2SchlauchEingangHiV8x14_a12";
    fCylinder(context, A12 + "s0", { "bottomCenter" : vector(-112.5, 3.745, 60) * millimeter, "topCenter" : vector(-112.5, -35, 60) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 12";
    unionAll(context, id + "p2SchlauchEingangHiV8x14_u12", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY)]), "Schlauch Eingang hi (8/14, R 28, 94 mm)", color(0.95, 0.62, 0.25));
}

function p2_p2SchlauchQvHiObenV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2SchlauchQvHiObenV8x14_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-21.5, -42, 86.5) * millimeter, "topCenter" : vector(-98.5, -42, 86.5) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2SchlauchQvHiObenV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch QV hi oben (8/14, R 28, 77 mm)", color(0.95, 0.62, 0.25));
}

function p2_p2SchlauchQvHiUntenV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2SchlauchQvHiUntenV8x14_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-21.5, -42, 37.5) * millimeter, "topCenter" : vector(-98.5, -42, 37.5) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2SchlauchQvHiUntenV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch QV hi unten (8/14, R 28, 77 mm)", color(0.95, 0.62, 0.25));
}

function p2_p2SchlauchAblassHiV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2SchlauchAblassHiV8x14_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-7.5, -35, 75) * millimeter, "topCenter" : vector(-7.5, 56.2, 75) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2SchlauchAblassHiV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch Ablass hi (8/14, R 28, 91 mm)", color(0.95, 0.62, 0.25));
}

function p2_p2SchlauchEingangLoV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2SchlauchEingangLoV8x14_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-89, 44, 56) * millimeter, "topCenter" : vector(-89, 44, 72.6) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Körper Stufe 1";
    const A1 = id + "p2SchlauchEingangLoV8x14_a1";
    fCylinder(context, A1 + "s0", { "bottomCenter" : vector(-89.028, 44.015, 71.401) * millimeter, "topCenter" : vector(-88.837, 43.914, 75.526) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 1";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u1", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY)]));
    prog[] = "Körper Stufe 2";
    const A2 = id + "p2SchlauchEingangLoV8x14_a2";
    fCylinder(context, A2 + "s0", { "bottomCenter" : vector(-88.947, 43.972, 74.334) * millimeter, "topCenter" : vector(-88.376, 43.67, 78.414) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Körper Stufe 3";
    const A3 = id + "p2SchlauchEingangLoV8x14_a3";
    fCylinder(context, A3 + "s0", { "bottomCenter" : vector(-88.596, 43.786, 77.242) * millimeter, "topCenter" : vector(-87.652, 43.286, 81.232) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 3";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u3", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY)]));
    prog[] = "Körper Stufe 4";
    const A4 = id + "p2SchlauchEingangLoV8x14_a4";
    fCylinder(context, A4 + "s0", { "bottomCenter" : vector(-87.979, 43.459, 80.092) * millimeter, "topCenter" : vector(-86.671, 42.767, 83.949) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 4";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u4", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]));
    prog[] = "Körper Stufe 5";
    const A5 = id + "p2SchlauchEingangLoV8x14_a5";
    fCylinder(context, A5 + "s0", { "bottomCenter" : vector(-87.101, 42.995, 82.854) * millimeter, "topCenter" : vector(-85.444, 42.117, 86.535) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 5";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u5", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY)]));
    prog[] = "Körper Stufe 6";
    const A6 = id + "p2SchlauchEingangLoV8x14_a6";
    fCylinder(context, A6 + "s0", { "bottomCenter" : vector(-85.973, 42.398, 85.497) * millimeter, "topCenter" : vector(-83.985, 41.345, 88.961) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 6";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u6", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY)]));
    prog[] = "Körper Stufe 7";
    const A7 = id + "p2SchlauchEingangLoV8x14_a7";
    fCylinder(context, A7 + "s0", { "bottomCenter" : vector(-84.608, 41.675, 87.992) * millimeter, "topCenter" : vector(-82.31, 40.458, 91.202) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 7";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u7", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY)]));
    prog[] = "Körper Stufe 8";
    const A8 = id + "p2SchlauchEingangLoV8x14_a8";
    fCylinder(context, A8 + "s0", { "bottomCenter" : vector(-83.019, 40.833, 90.311) * millimeter, "topCenter" : vector(-80.437, 39.467, 93.232) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 8";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u8", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY)]));
    prog[] = "Körper Stufe 9";
    const A9 = id + "p2SchlauchEingangLoV8x14_a9";
    fCylinder(context, A9 + "s0", { "bottomCenter" : vector(-81.224, 39.883, 92.43) * millimeter, "topCenter" : vector(-78.387, 38.381, 95.03) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 9";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u9", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY)]));
    prog[] = "Körper Stufe 10";
    const A10 = id + "p2SchlauchEingangLoV8x14_a10";
    fCylinder(context, A10 + "s0", { "bottomCenter" : vector(-79.244, 38.835, 94.326) * millimeter, "topCenter" : vector(-76.182, 37.214, 96.575) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 10";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u10", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY)]));
    prog[] = "Körper Stufe 11";
    const A11 = id + "p2SchlauchEingangLoV8x14_a11";
    fCylinder(context, A11 + "s0", { "bottomCenter" : vector(-77.099, 37.7, 95.976) * millimeter, "topCenter" : vector(-73.847, 35.978, 97.852) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 11";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u11", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY)]));
    prog[] = "Körper Stufe 12";
    const A12 = id + "p2SchlauchEingangLoV8x14_a12";
    fCylinder(context, A12 + "s0", { "bottomCenter" : vector(-74.814, 36.49, 97.364) * millimeter, "topCenter" : vector(-71.406, 34.685, 98.845) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 12";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u12", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY)]));
    prog[] = "Körper Stufe 13";
    const A13 = id + "p2SchlauchEingangLoV8x14_a13";
    fCylinder(context, A13 + "s0", { "bottomCenter" : vector(-72.413, 35.219, 98.474) * millimeter, "topCenter" : vector(-68.887, 33.352, 99.543) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 13";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u13", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY)]));
    prog[] = "Körper Stufe 14";
    const A14 = id + "p2SchlauchEingangLoV8x14_a14";
    fCylinder(context, A14 + "s0", { "bottomCenter" : vector(-69.923, 33.9, 99.294) * millimeter, "topCenter" : vector(-66.317, 31.991, 99.94) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 14";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u14", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY)]));
    prog[] = "Körper Stufe 15";
    const A15 = id + "p2SchlauchEingangLoV8x14_a15";
    fCylinder(context, A15 + "s0", { "bottomCenter" : vector(-67.37, 32.549, 99.815) * millimeter, "topCenter" : vector(-63.724, 30.619, 100.031) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 15";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u15", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY)]));
    prog[] = "Körper Stufe 16";
    const A16 = id + "p2SchlauchEingangLoV8x14_a16";
    fCylinder(context, A16 + "s0", { "bottomCenter" : vector(-64.784, 31.18, 100) * millimeter, "topCenter" : vector(-60.616, 28.973, 100) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 16";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u16", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY)]));
    prog[] = "Körper Stufe 17";
    const A17 = id + "p2SchlauchEingangLoV8x14_a17";
    fCylinder(context, A17 + "s0", { "bottomCenter" : vector(-61.69, 29.509, 100) * millimeter, "topCenter" : vector(-58.135, 27.843, 100) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 17";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u17", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY)]));
    prog[] = "Körper Stufe 18";
    const A18 = id + "p2SchlauchEingangLoV8x14_a18";
    fCylinder(context, A18 + "s0", { "bottomCenter" : vector(-59.244, 28.298, 100) * millimeter, "topCenter" : vector(-55.544, 26.986, 100) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 18";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u18", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY)]));
    prog[] = "Körper Stufe 19";
    const A19 = id + "p2SchlauchEingangLoV8x14_a19";
    fCylinder(context, A19 + "s0", { "bottomCenter" : vector(-56.692, 27.331, 100) * millimeter, "topCenter" : vector(-52.882, 26.385, 100) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 19";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u19", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY)]));
    prog[] = "Körper Stufe 20";
    const A20 = id + "p2SchlauchEingangLoV8x14_a20";
    fCylinder(context, A20 + "s0", { "bottomCenter" : vector(-54.058, 26.617, 100) * millimeter, "topCenter" : vector(-50.174, 26.045, 100) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 20";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u20", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY)]));
    prog[] = "Körper Stufe 21";
    const A21 = id + "p2SchlauchEingangLoV8x14_a21";
    fCylinder(context, A21 + "s0", { "bottomCenter" : vector(-51.367, 26.162, 100) * millimeter, "topCenter" : vector(-47.446, 25.971, 100) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 21";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u21", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY)]));
    prog[] = "Körper Stufe 22";
    const A22 = id + "p2SchlauchEingangLoV8x14_a22";
    fCylinder(context, A22 + "s0", { "bottomCenter" : vector(-48.645, 26, 100) * millimeter, "topCenter" : vector(85.1, 26, 100) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 22";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u22", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY)]));
    prog[] = "Körper Stufe 23";
    const A23 = id + "p2SchlauchEingangLoV8x14_a23";
    fCylinder(context, A23 + "s0", { "bottomCenter" : vector(83.901, 26.019, 100.025) * millimeter, "topCenter" : vector(88.026, 25.887, 99.854) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 23";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u23", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY)]));
    prog[] = "Körper Stufe 24";
    const A24 = id + "p2SchlauchEingangLoV8x14_a24";
    fCylinder(context, A24 + "s0", { "bottomCenter" : vector(86.834, 25.964, 99.953) * millimeter, "topCenter" : vector(90.914, 25.568, 99.442) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 24";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u24", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY)]));
    prog[] = "Körper Stufe 25";
    const A25 = id + "p2SchlauchEingangLoV8x14_a25";
    fCylinder(context, A25 + "s0", { "bottomCenter" : vector(89.742, 25.72, 99.639) * millimeter, "topCenter" : vector(93.732, 25.065, 98.794) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 25";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u25", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY)]));
    prog[] = "Körper Stufe 26";
    const A26 = id + "p2SchlauchEingangLoV8x14_a26";
    fCylinder(context, A26 + "s0", { "bottomCenter" : vector(92.592, 25.292, 99.087) * millimeter, "topCenter" : vector(96.449, 24.385, 97.917) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 26";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u26", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY)]));
    prog[] = "Körper Stufe 27";
    const A27 = id + "p2SchlauchEingangLoV8x14_a27";
    fCylinder(context, A27 + "s0", { "bottomCenter" : vector(95.354, 24.684, 98.302) * millimeter, "topCenter" : vector(99.035, 23.535, 96.82) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 27";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u27", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY)]));
    prog[] = "Körper Stufe 28";
    const A28 = id + "p2SchlauchEingangLoV8x14_a28";
    fCylinder(context, A28 + "s0", { "bottomCenter" : vector(97.997, 23.902, 97.293) * millimeter, "topCenter" : vector(101.461, 22.524, 95.515) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 28";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u28", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY)]));
    prog[] = "Körper Stufe 29";
    const A29 = id + "p2SchlauchEingangLoV8x14_a29";
    fCylinder(context, A29 + "s0", { "bottomCenter" : vector(100.492, 22.956, 96.072) * millimeter, "topCenter" : vector(103.702, 21.363, 94.017) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 29";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u29", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY)]));
    prog[] = "Körper Stufe 30";
    const A30 = id + "p2SchlauchEingangLoV8x14_a30";
    fCylinder(context, A30 + "s0", { "bottomCenter" : vector(102.811, 21.854, 94.651) * millimeter, "topCenter" : vector(105.732, 20.065, 92.342) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 30";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u30", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY)]));
    prog[] = "Körper Stufe 31";
    const A31 = id + "p2SchlauchEingangLoV8x14_a31";
    fCylinder(context, A31 + "s0", { "bottomCenter" : vector(104.93, 20.611, 93.046) * millimeter, "topCenter" : vector(107.53, 18.644, 90.508) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 31";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u31", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY)]));
    prog[] = "Körper Stufe 32";
    const A32 = id + "p2SchlauchEingangLoV8x14_a32";
    fCylinder(context, A32 + "s0", { "bottomCenter" : vector(106.826, 19.238, 91.275) * millimeter, "topCenter" : vector(109.075, 17.116, 88.536) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 32";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u32", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY)]));
    prog[] = "Körper Stufe 33";
    const A33 = id + "p2SchlauchEingangLoV8x14_a33";
    fCylinder(context, A33 + "s0", { "bottomCenter" : vector(108.476, 17.751, 89.357) * millimeter, "topCenter" : vector(110.352, 15.497, 86.448) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 33";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u33", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY)]));
    prog[] = "Körper Stufe 34";
    const A34 = id + "p2SchlauchEingangLoV8x14_a34";
    fCylinder(context, A34 + "s0", { "bottomCenter" : vector(109.864, 16.167, 87.313) * millimeter, "topCenter" : vector(111.345, 13.805, 84.265) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 34";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u34", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY)]));
    prog[] = "Körper Stufe 35";
    const A35 = id + "p2SchlauchEingangLoV8x14_a35";
    fCylinder(context, A35 + "s0", { "bottomCenter" : vector(110.974, 14.503, 85.166) * millimeter, "topCenter" : vector(112.043, 12.059, 82.012) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 35";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u35", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY), qCreatedBy(A35, EntityType.BODY)]));
    prog[] = "Körper Stufe 36";
    const A36 = id + "p2SchlauchEingangLoV8x14_a36";
    fCylinder(context, A36 + "s0", { "bottomCenter" : vector(111.794, 12.777, 82.938) * millimeter, "topCenter" : vector(112.44, 10.278, 79.713) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 36";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u36", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY), qCreatedBy(A35, EntityType.BODY), qCreatedBy(A36, EntityType.BODY)]));
    prog[] = "Körper Stufe 37";
    const A37 = id + "p2SchlauchEingangLoV8x14_a37";
    fCylinder(context, A37 + "s0", { "bottomCenter" : vector(112.315, 11.008, 80.655) * millimeter, "topCenter" : vector(112.531, 8.481, 77.395) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 37";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u37", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY), qCreatedBy(A35, EntityType.BODY), qCreatedBy(A36, EntityType.BODY), qCreatedBy(A37, EntityType.BODY)]));
    prog[] = "Körper Stufe 38";
    const A38 = id + "p2SchlauchEingangLoV8x14_a38";
    fCylinder(context, A38 + "s0", { "bottomCenter" : vector(112.5, 9.216, 78.343) * millimeter, "topCenter" : vector(112.5, 3.04, 70.374) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 38";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u38", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY), qCreatedBy(A35, EntityType.BODY), qCreatedBy(A36, EntityType.BODY), qCreatedBy(A37, EntityType.BODY), qCreatedBy(A38, EntityType.BODY)]));
    prog[] = "Körper Stufe 39";
    const A39 = id + "p2SchlauchEingangLoV8x14_a39";
    fCylinder(context, A39 + "s0", { "bottomCenter" : vector(112.5, 3.798, 71.303) * millimeter, "topCenter" : vector(112.5, 1.169, 68.243) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 39";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u39", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY), qCreatedBy(A35, EntityType.BODY), qCreatedBy(A36, EntityType.BODY), qCreatedBy(A37, EntityType.BODY), qCreatedBy(A38, EntityType.BODY), qCreatedBy(A39, EntityType.BODY)]));
    prog[] = "Körper Stufe 40";
    const A40 = id + "p2SchlauchEingangLoV8x14_a40";
    fCylinder(context, A40 + "s0", { "bottomCenter" : vector(112.5, 1.995, 69.111) * millimeter, "topCenter" : vector(112.5, -0.931, 66.333) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 40";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u40", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY), qCreatedBy(A35, EntityType.BODY), qCreatedBy(A36, EntityType.BODY), qCreatedBy(A37, EntityType.BODY), qCreatedBy(A38, EntityType.BODY), qCreatedBy(A39, EntityType.BODY), qCreatedBy(A40, EntityType.BODY)]));
    prog[] = "Körper Stufe 41";
    const A41 = id + "p2SchlauchEingangLoV8x14_a41";
    fCylinder(context, A41 + "s0", { "bottomCenter" : vector(112.5, -0.021, 67.113) * millimeter, "topCenter" : vector(112.5, -3.213, 64.645) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 41";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u41", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY), qCreatedBy(A35, EntityType.BODY), qCreatedBy(A36, EntityType.BODY), qCreatedBy(A37, EntityType.BODY), qCreatedBy(A38, EntityType.BODY), qCreatedBy(A39, EntityType.BODY), qCreatedBy(A40, EntityType.BODY), qCreatedBy(A41, EntityType.BODY)]));
    prog[] = "Körper Stufe 42";
    const A42 = id + "p2SchlauchEingangLoV8x14_a42";
    fCylinder(context, A42 + "s0", { "bottomCenter" : vector(112.5, -2.229, 65.33) * millimeter, "topCenter" : vector(112.5, -5.653, 63.197) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 42";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u42", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY), qCreatedBy(A35, EntityType.BODY), qCreatedBy(A36, EntityType.BODY), qCreatedBy(A37, EntityType.BODY), qCreatedBy(A38, EntityType.BODY), qCreatedBy(A39, EntityType.BODY), qCreatedBy(A40, EntityType.BODY), qCreatedBy(A41, EntityType.BODY), qCreatedBy(A42, EntityType.BODY)]));
    prog[] = "Körper Stufe 43";
    const A43 = id + "p2SchlauchEingangLoV8x14_a43";
    fCylinder(context, A43 + "s0", { "bottomCenter" : vector(112.5, -4.605, 63.778) * millimeter, "topCenter" : vector(112.5, -8.228, 62.002) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 43";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u43", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY), qCreatedBy(A35, EntityType.BODY), qCreatedBy(A36, EntityType.BODY), qCreatedBy(A37, EntityType.BODY), qCreatedBy(A38, EntityType.BODY), qCreatedBy(A39, EntityType.BODY), qCreatedBy(A40, EntityType.BODY), qCreatedBy(A41, EntityType.BODY), qCreatedBy(A42, EntityType.BODY), qCreatedBy(A43, EntityType.BODY)]));
    prog[] = "Körper Stufe 44";
    const A44 = id + "p2SchlauchEingangLoV8x14_a44";
    fCylinder(context, A44 + "s0", { "bottomCenter" : vector(112.5, -7.127, 62.475) * millimeter, "topCenter" : vector(112.5, -10.91, 61.074) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 44";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u44", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY), qCreatedBy(A35, EntityType.BODY), qCreatedBy(A36, EntityType.BODY), qCreatedBy(A37, EntityType.BODY), qCreatedBy(A38, EntityType.BODY), qCreatedBy(A39, EntityType.BODY), qCreatedBy(A40, EntityType.BODY), qCreatedBy(A41, EntityType.BODY), qCreatedBy(A42, EntityType.BODY), qCreatedBy(A43, EntityType.BODY), qCreatedBy(A44, EntityType.BODY)]));
    prog[] = "Körper Stufe 45";
    const A45 = id + "p2SchlauchEingangLoV8x14_a45";
    fCylinder(context, A45 + "s0", { "bottomCenter" : vector(112.5, -9.767, 61.433) * millimeter, "topCenter" : vector(112.5, -13.673, 60.422) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 45";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u45", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY), qCreatedBy(A35, EntityType.BODY), qCreatedBy(A36, EntityType.BODY), qCreatedBy(A37, EntityType.BODY), qCreatedBy(A38, EntityType.BODY), qCreatedBy(A39, EntityType.BODY), qCreatedBy(A40, EntityType.BODY), qCreatedBy(A41, EntityType.BODY), qCreatedBy(A42, EntityType.BODY), qCreatedBy(A43, EntityType.BODY), qCreatedBy(A44, EntityType.BODY), qCreatedBy(A45, EntityType.BODY)]));
    prog[] = "Körper Stufe 46";
    const A46 = id + "p2SchlauchEingangLoV8x14_a46";
    fCylinder(context, A46 + "s0", { "bottomCenter" : vector(112.5, -12.499, 60.663) * millimeter, "topCenter" : vector(112.5, -16.487, 60.053) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 46";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u46", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY), qCreatedBy(A35, EntityType.BODY), qCreatedBy(A36, EntityType.BODY), qCreatedBy(A37, EntityType.BODY), qCreatedBy(A38, EntityType.BODY), qCreatedBy(A39, EntityType.BODY), qCreatedBy(A40, EntityType.BODY), qCreatedBy(A41, EntityType.BODY), qCreatedBy(A42, EntityType.BODY), qCreatedBy(A43, EntityType.BODY), qCreatedBy(A44, EntityType.BODY), qCreatedBy(A45, EntityType.BODY), qCreatedBy(A46, EntityType.BODY)]));
    prog[] = "Körper Stufe 47";
    const A47 = id + "p2SchlauchEingangLoV8x14_a47";
    fCylinder(context, A47 + "s0", { "bottomCenter" : vector(112.5, -15.294, 60.174) * millimeter, "topCenter" : vector(112.5, -19.324, 59.97) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 47";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u47", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY), qCreatedBy(A35, EntityType.BODY), qCreatedBy(A36, EntityType.BODY), qCreatedBy(A37, EntityType.BODY), qCreatedBy(A38, EntityType.BODY), qCreatedBy(A39, EntityType.BODY), qCreatedBy(A40, EntityType.BODY), qCreatedBy(A41, EntityType.BODY), qCreatedBy(A42, EntityType.BODY), qCreatedBy(A43, EntityType.BODY), qCreatedBy(A44, EntityType.BODY), qCreatedBy(A45, EntityType.BODY), qCreatedBy(A46, EntityType.BODY), qCreatedBy(A47, EntityType.BODY)]));
    prog[] = "Körper Stufe 48";
    const A48 = id + "p2SchlauchEingangLoV8x14_a48";
    fCylinder(context, A48 + "s0", { "bottomCenter" : vector(112.5, -18.124, 60) * millimeter, "topCenter" : vector(112.5, -35, 60) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 48";
    unionAll(context, id + "p2SchlauchEingangLoV8x14_u48", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY), qCreatedBy(A35, EntityType.BODY), qCreatedBy(A36, EntityType.BODY), qCreatedBy(A37, EntityType.BODY), qCreatedBy(A38, EntityType.BODY), qCreatedBy(A39, EntityType.BODY), qCreatedBy(A40, EntityType.BODY), qCreatedBy(A41, EntityType.BODY), qCreatedBy(A42, EntityType.BODY), qCreatedBy(A43, EntityType.BODY), qCreatedBy(A44, EntityType.BODY), qCreatedBy(A45, EntityType.BODY), qCreatedBy(A46, EntityType.BODY), qCreatedBy(A47, EntityType.BODY), qCreatedBy(A48, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY), qCreatedBy(A35, EntityType.BODY), qCreatedBy(A36, EntityType.BODY), qCreatedBy(A37, EntityType.BODY), qCreatedBy(A38, EntityType.BODY), qCreatedBy(A39, EntityType.BODY), qCreatedBy(A40, EntityType.BODY), qCreatedBy(A41, EntityType.BODY), qCreatedBy(A42, EntityType.BODY), qCreatedBy(A43, EntityType.BODY), qCreatedBy(A44, EntityType.BODY), qCreatedBy(A45, EntityType.BODY), qCreatedBy(A46, EntityType.BODY), qCreatedBy(A47, EntityType.BODY), qCreatedBy(A48, EntityType.BODY)]), "Schlauch Eingang lo (8/14, R 28, 304 mm)", color(0.95, 0.62, 0.25));
}

function p2_p2SchlauchQvLoObenV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2SchlauchQvLoObenV8x14_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(21.5, -42, 86.5) * millimeter, "topCenter" : vector(98.5, -42, 86.5) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2SchlauchQvLoObenV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch QV lo oben (8/14, R 28, 77 mm)", color(0.95, 0.62, 0.25));
}

function p2_p2SchlauchQvLoUntenV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2SchlauchQvLoUntenV8x14_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(21.5, -42, 37.5) * millimeter, "topCenter" : vector(98.5, -42, 37.5) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2SchlauchQvLoUntenV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch QV lo unten (8/14, R 28, 77 mm)", color(0.95, 0.62, 0.25));
}

function p2_p2SchlauchAblassLoV8x14(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2SchlauchAblassLoV8x14_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(7.5, -35, 75) * millimeter, "topCenter" : vector(7.5, 56.2, 75) * millimeter, "radius" : 7 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2SchlauchAblassLoV8x14_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch Ablass lo (8/14, R 28, 91 mm)", color(0.95, 0.62, 0.25));
}

function p2_p2BlendeEingangV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2BlendeEingangV6x12_a0";
    pgOp(context, A0 + "s0", vector(-101.5, 58.4, 48) * millimeter, vector(-1, 0, 0), vector(0, 0, 1), [[25, 21], [24.923, 21.78], [24.696, 22.531], [24.326, 23.222], [23.828, 23.828], [23.222, 24.326], [22.531, 24.696], [21.78, 24.923], [21, 25], [-21, 25], [-21.78, 24.923], [-22.531, 24.696], [-23.222, 24.326], [-23.828, 23.828], [-24.326, 23.222], [-24.696, 22.531], [-24.923, 21.78], [-25, 21], [-25, -21], [-24.923, -21.78], [-24.696, -22.531], [-24.326, -23.222], [-23.828, -23.828], [-23.222, -24.326], [-22.531, -24.696], [-21.78, -24.923], [-21, -25], [21, -25], [21.78, -24.923], [22.531, -24.696], [23.222, -24.326], [23.828, -23.828], [24.326, -23.222], [24.696, -22.531], [24.923, -21.78], [25, -21]], 4);
    pgOp(context, A0 + "s1", vector(-101.5, 56.2, 48) * millimeter, vector(-1, 0, 0), vector(0, 0, 1), [[14.7, 12], [14.648, 12.527], [14.494, 13.033], [14.245, 13.5], [13.909, 13.909], [13.5, 14.245], [13.033, 14.494], [12.527, 14.648], [12, 14.7], [-12, 14.7], [-12.527, 14.648], [-13.033, 14.494], [-13.5, 14.245], [-13.909, 13.909], [-14.245, 13.5], [-14.494, 13.033], [-14.648, 12.527], [-14.7, 12], [-14.7, -12], [-14.648, -12.527], [-14.494, -13.033], [-14.245, -13.5], [-13.909, -13.909], [-13.5, -14.245], [-13.033, -14.494], [-12.527, -14.648], [-12, -14.7], [12, -14.7], [12.527, -14.648], [13.033, -14.494], [13.5, -14.245], [13.909, -13.909], [14.245, -13.5], [14.494, -13.033], [14.648, -12.527], [14.7, -12]], 2.21);
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-109, 61.9, 48) * millimeter, "topCenter" : vector(-109, 74.4, 48) * millimeter, "radius" : 3.5 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(-109, 64.4, 48) * millimeter, "topCenter" : vector(-109, 64.9, 48) * millimeter, "radius" : 3.75 * millimeter });
    coneOp(context, A0 + "s4", vector(-109, 64.9, 48) * millimeter, vector(-109, 66.9, 48) * millimeter, 3.75, 3.5);
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(-109, 66.9, 48) * millimeter, "topCenter" : vector(-109, 67.4, 48) * millimeter, "radius" : 3.75 * millimeter });
    coneOp(context, A0 + "s6", vector(-109, 67.4, 48) * millimeter, vector(-109, 69.4, 48) * millimeter, 3.75, 3.5);
    fCylinder(context, A0 + "s7", { "bottomCenter" : vector(-109, 69.4, 48) * millimeter, "topCenter" : vector(-109, 69.9, 48) * millimeter, "radius" : 3.75 * millimeter });
    coneOp(context, A0 + "s8", vector(-109, 69.9, 48) * millimeter, vector(-109, 71.9, 48) * millimeter, 3.75, 3.5);
    fCylinder(context, A0 + "s9", { "bottomCenter" : vector(-109, 71.9, 48) * millimeter, "topCenter" : vector(-109, 72.4, 48) * millimeter, "radius" : 3.75 * millimeter });
    coneOp(context, A0 + "s10", vector(-109, 72.4, 48) * millimeter, vector(-109, 74.4, 48) * millimeter, 3.75, 3.5);
    fCylinder(context, A0 + "s11", { "bottomCenter" : vector(-109, 56.7, 48) * millimeter, "topCenter" : vector(-109, 44.7, 48) * millimeter, "radius" : 4 * millimeter });
    coneOp(context, A0 + "s12", vector(-109, 44.7, 48) * millimeter, vector(-109, 44.2, 48) * millimeter, 4, 3.5);
    coneOp(context, A0 + "s13", vector(-109, 56.5, 48) * millimeter, vector(-109, 54.2, 48) * millimeter, 6.3, 4);
    fCylinder(context, A0 + "s14", { "bottomCenter" : vector(-89, 61.9, 48) * millimeter, "topCenter" : vector(-89, 78.6, 48) * millimeter, "radius" : 11.25 * millimeter });
    fCylinder(context, A0 + "s15", { "bottomCenter" : vector(-89, 65.4, 48) * millimeter, "topCenter" : vector(-89, 66.2, 48) * millimeter, "radius" : 12 * millimeter });
    coneOp(context, A0 + "s16", vector(-89, 66.2, 48) * millimeter, vector(-89, 68.7, 48) * millimeter, 12, 11.25);
    fCylinder(context, A0 + "s17", { "bottomCenter" : vector(-89, 68.7, 48) * millimeter, "topCenter" : vector(-89, 69.5, 48) * millimeter, "radius" : 12 * millimeter });
    coneOp(context, A0 + "s18", vector(-89, 69.5, 48) * millimeter, vector(-89, 72, 48) * millimeter, 12, 11.25);
    fCylinder(context, A0 + "s19", { "bottomCenter" : vector(-89, 72, 48) * millimeter, "topCenter" : vector(-89, 72.8, 48) * millimeter, "radius" : 12 * millimeter });
    coneOp(context, A0 + "s20", vector(-89, 72.8, 48) * millimeter, vector(-89, 75.3, 48) * millimeter, 12, 11.25);
    fCylinder(context, A0 + "s21", { "bottomCenter" : vector(-89, 75.3, 48) * millimeter, "topCenter" : vector(-89, 76.1, 48) * millimeter, "radius" : 12 * millimeter });
    coneOp(context, A0 + "s22", vector(-89, 76.1, 48) * millimeter, vector(-89, 78.6, 48) * millimeter, 12, 11.25);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2BlendeEingangV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2BlendeEingangV6x12_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(-109, 61.9, 48) * millimeter, "topCenter" : vector(-109, 43.2, 48) * millimeter, "radius" : 3 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(-109, 75.4, 48) * millimeter, "topCenter" : vector(-109, 61.4, 48) * millimeter, "radius" : 2.6 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(-89, 79.6, 48) * millimeter, "topCenter" : vector(-89, 61.4, 48) * millimeter, "radius" : 10.2 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(-81.5, 63.4, 28) * millimeter, "topCenter" : vector(-81.5, 57.4, 28) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(-81.5, 63.4, 68) * millimeter, "topCenter" : vector(-81.5, 57.4, 68) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o5", { "bottomCenter" : vector(-121.5, 63.4, 28) * millimeter, "topCenter" : vector(-121.5, 57.4, 28) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o6", { "bottomCenter" : vector(-121.5, 63.4, 68) * millimeter, "topCenter" : vector(-121.5, 57.4, 68) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2BlendeEingangV6x12_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Körper Stufe 2";
    const A2 = id + "p2BlendeEingangV6x12_a2";
    fCuboid(context, A2 + "s0", { "corner1" : vector(-95, 38, 42) * millimeter, "corner2" : vector(-83, 55.7, 56) * millimeter });
    fCuboid(context, A2 + "s1", { "corner1" : vector(-95, 55, 42) * millimeter, "corner2" : vector(-87, 56.21, 56) * millimeter });
    fCylinder(context, A2 + "s2", { "bottomCenter" : vector(-89, 44, 56) * millimeter, "topCenter" : vector(-89, 44, 68) * millimeter, "radius" : 4 * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "p2BlendeEingangV6x12_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]), "Doppelblende Eingang hi (O2) + lo (CPAP 22), innen 6x12, lo als Winkeltülle nach oben", color(0.35, 0.62, 0.45));
}

function p2_p2BlendeAblassV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2BlendeAblassV6x12_a0";
    pgOp(context, A0 + "s0", vector(0, 58.4, 75) * millimeter, vector(-1, 0, 0), vector(0, 0, 1), [[25, 21], [24.923, 21.78], [24.696, 22.531], [24.326, 23.222], [23.828, 23.828], [23.222, 24.326], [22.531, 24.696], [21.78, 24.923], [21, 25], [-21, 25], [-21.78, 24.923], [-22.531, 24.696], [-23.222, 24.326], [-23.828, 23.828], [-24.326, 23.222], [-24.696, 22.531], [-24.923, 21.78], [-25, 21], [-25, -21], [-24.923, -21.78], [-24.696, -22.531], [-24.326, -23.222], [-23.828, -23.828], [-23.222, -24.326], [-22.531, -24.696], [-21.78, -24.923], [-21, -25], [21, -25], [21.78, -24.923], [22.531, -24.696], [23.222, -24.326], [23.828, -23.828], [24.326, -23.222], [24.696, -22.531], [24.923, -21.78], [25, -21]], 4);
    pgOp(context, A0 + "s1", vector(0, 56.2, 75) * millimeter, vector(-1, 0, 0), vector(0, 0, 1), [[14.7, 12], [14.648, 12.527], [14.494, 13.033], [14.245, 13.5], [13.909, 13.909], [13.5, 14.245], [13.033, 14.494], [12.527, 14.648], [12, 14.7], [-12, 14.7], [-12.527, 14.648], [-13.033, 14.494], [-13.5, 14.245], [-13.909, 13.909], [-14.245, 13.5], [-14.494, 13.033], [-14.648, 12.527], [-14.7, 12], [-14.7, -12], [-14.648, -12.527], [-14.494, -13.033], [-14.245, -13.5], [-13.909, -13.909], [-13.5, -14.245], [-13.033, -14.494], [-12.527, -14.648], [-12, -14.7], [12, -14.7], [12.527, -14.648], [13.033, -14.494], [13.5, -14.245], [13.909, -13.909], [14.245, -13.5], [14.494, -13.033], [14.648, -12.527], [14.7, -12]], 2.21);
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(7.5, 61.9, 75) * millimeter, "topCenter" : vector(7.5, 75.8, 75) * millimeter, "radius" : 5 * millimeter });
    coneOp(context, A0 + "s3", vector(7.5, 75.8, 75) * millimeter, vector(7.5, 76.4, 75) * millimeter, 5, 4.4);
    coneOp(context, A0 + "s4", vector(7.5, 62.1, 75) * millimeter, vector(7.5, 64.4, 75) * millimeter, 7.3, 5);
    fCylinder(context, A0 + "s5", { "bottomCenter" : vector(7.5, 56.7, 75) * millimeter, "topCenter" : vector(7.5, 44.7, 75) * millimeter, "radius" : 4 * millimeter });
    coneOp(context, A0 + "s6", vector(7.5, 44.7, 75) * millimeter, vector(7.5, 44.2, 75) * millimeter, 4, 3.5);
    coneOp(context, A0 + "s7", vector(7.5, 56.5, 75) * millimeter, vector(7.5, 54.2, 75) * millimeter, 6.3, 4);
    fCylinder(context, A0 + "s8", { "bottomCenter" : vector(-7.5, 61.9, 75) * millimeter, "topCenter" : vector(-7.5, 75.8, 75) * millimeter, "radius" : 5 * millimeter });
    coneOp(context, A0 + "s9", vector(-7.5, 75.8, 75) * millimeter, vector(-7.5, 76.4, 75) * millimeter, 5, 4.4);
    coneOp(context, A0 + "s10", vector(-7.5, 62.1, 75) * millimeter, vector(-7.5, 64.4, 75) * millimeter, 7.3, 5);
    fCylinder(context, A0 + "s11", { "bottomCenter" : vector(-7.5, 56.7, 75) * millimeter, "topCenter" : vector(-7.5, 44.7, 75) * millimeter, "radius" : 4 * millimeter });
    coneOp(context, A0 + "s12", vector(-7.5, 44.7, 75) * millimeter, vector(-7.5, 44.2, 75) * millimeter, 4, 3.5);
    coneOp(context, A0 + "s13", vector(-7.5, 56.5, 75) * millimeter, vector(-7.5, 54.2, 75) * millimeter, 6.3, 4);
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2BlendeAblassV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Schnittkörper Stufe 1";
    const C1 = id + "p2BlendeAblassV6x12_c1";
    fCylinder(context, C1 + "o0", { "bottomCenter" : vector(7.5, 62.9, 75) * millimeter, "topCenter" : vector(7.5, 43.2, 75) * millimeter, "radius" : 3 * millimeter });
    fCylinder(context, C1 + "o1", { "bottomCenter" : vector(7.5, 77.4, 75) * millimeter, "topCenter" : vector(7.5, 62.4, 75) * millimeter, "radius" : 3.75 * millimeter });
    fCylinder(context, C1 + "o2", { "bottomCenter" : vector(-7.5, 62.9, 75) * millimeter, "topCenter" : vector(-7.5, 43.2, 75) * millimeter, "radius" : 3 * millimeter });
    fCylinder(context, C1 + "o3", { "bottomCenter" : vector(-7.5, 77.4, 75) * millimeter, "topCenter" : vector(-7.5, 62.4, 75) * millimeter, "radius" : 3.75 * millimeter });
    fCylinder(context, C1 + "o4", { "bottomCenter" : vector(20, 63.4, 55) * millimeter, "topCenter" : vector(20, 57.4, 55) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o5", { "bottomCenter" : vector(20, 63.4, 95) * millimeter, "topCenter" : vector(20, 57.4, 95) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o6", { "bottomCenter" : vector(-20, 63.4, 55) * millimeter, "topCenter" : vector(-20, 57.4, 55) * millimeter, "radius" : 1.7 * millimeter });
    fCylinder(context, C1 + "o7", { "bottomCenter" : vector(-20, 63.4, 95) * millimeter, "topCenter" : vector(-20, 57.4, 95) * millimeter, "radius" : 1.7 * millimeter });
    prog[] = "Abziehen Stufe 1";
    cutAll(context, id + "p2BlendeAblassV6x12_x1", qUnion([qCreatedBy(A0, EntityType.BODY)]), qCreatedBy(C1, EntityType.BODY));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Doppelblende Ablass hi + lo (innen 6x12, außen 8/14)", color(0.35, 0.62, 0.45));
}

function p2_p2SplitterHiV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2SplitterHiV6x12_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-118.5, -48, 31.5) * millimeter, "corner2" : vector(-98.5, -36, 92.5) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-98.5, -42, 86.5) * millimeter, "topCenter" : vector(-86.5, -42, 86.5) * millimeter, "radius" : 4 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-98.5, -42, 37.5) * millimeter, "topCenter" : vector(-86.5, -42, 37.5) * millimeter, "radius" : 4 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(-112.5, -36, 60) * millimeter, "topCenter" : vector(-112.5, -24, 60) * millimeter, "radius" : 4 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2SplitterHiV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Splitter hi außen (6x12)", color(0.55, 0.55, 0.85));
}

function p2_p2WAblassHiV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2WAblassHiV6x12_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-21.5, -48, 69) * millimeter, "corner2" : vector(-0.5, -36, 92.5) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-21.5, -42, 86.5) * millimeter, "topCenter" : vector(-33.5, -42, 86.5) * millimeter, "radius" : 4 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-7.5, -36, 75) * millimeter, "topCenter" : vector(-7.5, -24, 75) * millimeter, "radius" : 4 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2WAblassHiV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Ablass-Winkel hi innen (6x12)", color(0.55, 0.55, 0.85));
}

function p2_p2WZufuhrHiV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2WZufuhrHiV6x12_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(-21.5, -62, 31.5) * millimeter, "corner2" : vector(-0.5, -36, 44.5) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(-21.5, -42, 37.5) * millimeter, "topCenter" : vector(-33.5, -42, 37.5) * millimeter, "radius" : 4 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(-7.5, -56, 44.5) * millimeter, "topCenter" : vector(-7.5, -56, 56.5) * millimeter, "radius" : 4 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2WZufuhrHiV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Zufuhr-Winkel hi mit Reduzierung 6x12 -> 6/12", color(0.55, 0.55, 0.85));
}

function p2_p2SplitterLoV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2SplitterLoV6x12_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(98.5, -48, 31.5) * millimeter, "corner2" : vector(118.5, -36, 92.5) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(98.5, -42, 86.5) * millimeter, "topCenter" : vector(86.5, -42, 86.5) * millimeter, "radius" : 4 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(98.5, -42, 37.5) * millimeter, "topCenter" : vector(86.5, -42, 37.5) * millimeter, "radius" : 4 * millimeter });
    fCylinder(context, A0 + "s3", { "bottomCenter" : vector(112.5, -36, 60) * millimeter, "topCenter" : vector(112.5, -24, 60) * millimeter, "radius" : 4 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2SplitterLoV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Splitter lo außen (6x12)", color(0.55, 0.55, 0.85));
}

function p2_p2WAblassLoV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2WAblassLoV6x12_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(0.5, -48, 69) * millimeter, "corner2" : vector(21.5, -36, 92.5) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(21.5, -42, 86.5) * millimeter, "topCenter" : vector(33.5, -42, 86.5) * millimeter, "radius" : 4 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(7.5, -36, 75) * millimeter, "topCenter" : vector(7.5, -24, 75) * millimeter, "radius" : 4 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2WAblassLoV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Ablass-Winkel lo innen (6x12)", color(0.55, 0.55, 0.85));
}

function p2_p2WZufuhrLoV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2WZufuhrLoV6x12_a0";
    fCuboid(context, A0 + "s0", { "corner1" : vector(0.5, -62, 31.5) * millimeter, "corner2" : vector(21.5, -36, 44.5) * millimeter });
    fCylinder(context, A0 + "s1", { "bottomCenter" : vector(21.5, -42, 37.5) * millimeter, "topCenter" : vector(33.5, -42, 37.5) * millimeter, "radius" : 4 * millimeter });
    fCylinder(context, A0 + "s2", { "bottomCenter" : vector(7.5, -56, 44.5) * millimeter, "topCenter" : vector(7.5, -56, 56.5) * millimeter, "radius" : 4 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2WZufuhrLoV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Zufuhr-Winkel lo mit Reduzierung 6x12 -> 6/12", color(0.55, 0.55, 0.85));
}

function p2_p2SchlauchEingangHiV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2SchlauchEingangHiV6x12_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-109, 56.2, 48) * millimeter, "topCenter" : vector(-109, 39.275, 48) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2SchlauchEingangHiV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Körper Stufe 1";
    const A1 = id + "p2SchlauchEingangHiV6x12_a1";
    fCylinder(context, A1 + "s0", { "bottomCenter" : vector(-108.992, 40.475, 47.972) * millimeter, "topCenter" : vector(-109.039, 36.975, 48.134) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 1";
    unionAll(context, id + "p2SchlauchEingangHiV6x12_u1", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY)]));
    prog[] = "Körper Stufe 2";
    const A2 = id + "p2SchlauchEingangHiV6x12_a2";
    fCylinder(context, A2 + "s0", { "bottomCenter" : vector(-109.007, 38.168, 48.023) * millimeter, "topCenter" : vector(-109.148, 34.7, 48.506) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "p2SchlauchEingangHiV6x12_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Körper Stufe 3";
    const A3 = id + "p2SchlauchEingangHiV6x12_a3";
    fCylinder(context, A3 + "s0", { "bottomCenter" : vector(-109.084, 35.877, 48.287) * millimeter, "topCenter" : vector(-109.317, 32.473, 49.087) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 3";
    unionAll(context, id + "p2SchlauchEingangHiV6x12_u3", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY)]));
    prog[] = "Körper Stufe 4";
    const A4 = id + "p2SchlauchEingangHiV6x12_a4";
    fCylinder(context, A4 + "s0", { "bottomCenter" : vector(-109.222, 33.623, 48.76) * millimeter, "topCenter" : vector(-109.545, 30.315, 49.869) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 4";
    unionAll(context, id + "p2SchlauchEingangHiV6x12_u4", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]));
    prog[] = "Körper Stufe 5";
    const A5 = id + "p2SchlauchEingangHiV6x12_a5";
    fCylinder(context, A5 + "s0", { "bottomCenter" : vector(-109.419, 31.426, 49.438) * millimeter, "topCenter" : vector(-109.83, 28.244, 50.847) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 5";
    unionAll(context, id + "p2SchlauchEingangHiV6x12_u5", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY)]));
    prog[] = "Körper Stufe 6";
    const A6 = id + "p2SchlauchEingangHiV6x12_a6";
    fCylinder(context, A6 + "s0", { "bottomCenter" : vector(-109.682, 29.321, 50.339) * millimeter, "topCenter" : vector(-111.818, 14.679, 57.661) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 6";
    unionAll(context, id + "p2SchlauchEingangHiV6x12_u6", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY)]));
    prog[] = "Körper Stufe 7";
    const A7 = id + "p2SchlauchEingangHiV6x12_a7";
    fCylinder(context, A7 + "s0", { "bottomCenter" : vector(-111.67, 15.756, 57.153) * millimeter, "topCenter" : vector(-112.081, 12.574, 58.562) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 7";
    unionAll(context, id + "p2SchlauchEingangHiV6x12_u7", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY)]));
    prog[] = "Körper Stufe 8";
    const A8 = id + "p2SchlauchEingangHiV6x12_a8";
    fCylinder(context, A8 + "s0", { "bottomCenter" : vector(-111.955, 13.685, 58.131) * millimeter, "topCenter" : vector(-112.278, 10.377, 59.24) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 8";
    unionAll(context, id + "p2SchlauchEingangHiV6x12_u8", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY)]));
    prog[] = "Körper Stufe 9";
    const A9 = id + "p2SchlauchEingangHiV6x12_a9";
    fCylinder(context, A9 + "s0", { "bottomCenter" : vector(-112.183, 11.527, 58.913) * millimeter, "topCenter" : vector(-112.416, 8.123, 59.713) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 9";
    unionAll(context, id + "p2SchlauchEingangHiV6x12_u9", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY)]));
    prog[] = "Körper Stufe 10";
    const A10 = id + "p2SchlauchEingangHiV6x12_a10";
    fCylinder(context, A10 + "s0", { "bottomCenter" : vector(-112.352, 9.3, 59.494) * millimeter, "topCenter" : vector(-112.493, 5.832, 59.977) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 10";
    unionAll(context, id + "p2SchlauchEingangHiV6x12_u10", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY)]));
    prog[] = "Körper Stufe 11";
    const A11 = id + "p2SchlauchEingangHiV6x12_a11";
    fCylinder(context, A11 + "s0", { "bottomCenter" : vector(-112.461, 7.025, 59.866) * millimeter, "topCenter" : vector(-112.508, 3.525, 60.028) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 11";
    unionAll(context, id + "p2SchlauchEingangHiV6x12_u11", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY)]));
    prog[] = "Körper Stufe 12";
    const A12 = id + "p2SchlauchEingangHiV6x12_a12";
    fCylinder(context, A12 + "s0", { "bottomCenter" : vector(-112.5, 4.725, 60) * millimeter, "topCenter" : vector(-112.5, -36, 60) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 12";
    unionAll(context, id + "p2SchlauchEingangHiV6x12_u12", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY)]), "Schlauch Eingang hi (6/12, R 24, 95 mm)", color(0.45, 0.68, 0.92));
}

function p2_p2SchlauchQvHiObenV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2SchlauchQvHiObenV6x12_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-21.5, -42, 86.5) * millimeter, "topCenter" : vector(-98.5, -42, 86.5) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2SchlauchQvHiObenV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch QV hi oben (6/12, R 24, 77 mm)", color(0.45, 0.68, 0.92));
}

function p2_p2SchlauchQvHiUntenV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2SchlauchQvHiUntenV6x12_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-21.5, -42, 37.5) * millimeter, "topCenter" : vector(-98.5, -42, 37.5) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2SchlauchQvHiUntenV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch QV hi unten (6/12, R 24, 77 mm)", color(0.45, 0.68, 0.92));
}

function p2_p2SchlauchAblassHiV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2SchlauchAblassHiV6x12_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-7.5, -36, 75) * millimeter, "topCenter" : vector(-7.5, 56.2, 75) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2SchlauchAblassHiV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch Ablass hi (6/12, R 24, 92 mm)", color(0.45, 0.68, 0.92));
}

function p2_p2SchlauchEingangLoV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2SchlauchEingangLoV6x12_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(-89, 44, 56) * millimeter, "topCenter" : vector(-89, 44, 76.6) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Körper Stufe 1";
    const A1 = id + "p2SchlauchEingangLoV6x12_a1";
    fCylinder(context, A1 + "s0", { "bottomCenter" : vector(-89.028, 44.015, 75.401) * millimeter, "topCenter" : vector(-88.856, 43.924, 79.108) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 1";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u1", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY)]));
    prog[] = "Körper Stufe 2";
    const A2 = id + "p2SchlauchEingangLoV6x12_a2";
    fCylinder(context, A2 + "s0", { "bottomCenter" : vector(-88.967, 43.982, 77.916) * millimeter, "topCenter" : vector(-88.454, 43.711, 81.582) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 2";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u2", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY)]));
    prog[] = "Körper Stufe 3";
    const A3 = id + "p2SchlauchEingangLoV6x12_a3";
    fCylinder(context, A3 + "s0", { "bottomCenter" : vector(-88.674, 43.827, 80.41) * millimeter, "topCenter" : vector(-87.825, 43.378, 83.996) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 3";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u3", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY)]));
    prog[] = "Körper Stufe 4";
    const A4 = id + "p2SchlauchEingangLoV6x12_a4";
    fCylinder(context, A4 + "s0", { "bottomCenter" : vector(-88.152, 43.551, 82.856) * millimeter, "topCenter" : vector(-86.976, 42.929, 86.322) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 4";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u4", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY)]));
    prog[] = "Körper Stufe 5";
    const A5 = id + "p2SchlauchEingangLoV6x12_a5";
    fCylinder(context, A5 + "s0", { "bottomCenter" : vector(-87.407, 43.157, 85.227) * millimeter, "topCenter" : vector(-85.918, 42.368, 88.535) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 5";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u5", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY)]));
    prog[] = "Körper Stufe 6";
    const A6 = id + "p2SchlauchEingangLoV6x12_a6";
    fCylinder(context, A6 + "s0", { "bottomCenter" : vector(-86.447, 42.648, 87.497) * millimeter, "topCenter" : vector(-84.66, 41.702, 90.61) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 6";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u6", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY)]));
    prog[] = "Körper Stufe 7";
    const A7 = id + "p2SchlauchEingangLoV6x12_a7";
    fCylinder(context, A7 + "s0", { "bottomCenter" : vector(-85.283, 42.032, 89.641) * millimeter, "topCenter" : vector(-83.218, 40.939, 92.525) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 7";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u7", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY)]));
    prog[] = "Körper Stufe 8";
    const A8 = id + "p2SchlauchEingangLoV6x12_a8";
    fCylinder(context, A8 + "s0", { "bottomCenter" : vector(-83.927, 41.314, 91.635) * millimeter, "topCenter" : vector(-81.607, 40.086, 94.26) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 8";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u8", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY)]));
    prog[] = "Körper Stufe 9";
    const A9 = id + "p2SchlauchEingangLoV6x12_a9";
    fCylinder(context, A9 + "s0", { "bottomCenter" : vector(-82.394, 40.503, 93.458) * millimeter, "topCenter" : vector(-79.844, 39.153, 95.794) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 9";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u9", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY)]));
    prog[] = "Körper Stufe 10";
    const A10 = id + "p2SchlauchEingangLoV6x12_a10";
    fCylinder(context, A10 + "s0", { "bottomCenter" : vector(-80.701, 39.607, 95.09) * millimeter, "topCenter" : vector(-77.95, 38.15, 97.111) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 10";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u10", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY)]));
    prog[] = "Körper Stufe 11";
    const A11 = id + "p2SchlauchEingangLoV6x12_a11";
    fCylinder(context, A11 + "s0", { "bottomCenter" : vector(-78.867, 38.635, 96.512) * millimeter, "topCenter" : vector(-75.944, 37.088, 98.197) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 11";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u11", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY)]));
    prog[] = "Körper Stufe 12";
    const A12 = id + "p2SchlauchEingangLoV6x12_a12";
    fCylinder(context, A12 + "s0", { "bottomCenter" : vector(-76.911, 37.6, 97.71) * millimeter, "topCenter" : vector(-73.849, 35.979, 99.04) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 12";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u12", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY)]));
    prog[] = "Körper Stufe 13";
    const A13 = id + "p2SchlauchEingangLoV6x12_a13";
    fCylinder(context, A13 + "s0", { "bottomCenter" : vector(-74.856, 36.512, 98.67) * millimeter, "topCenter" : vector(-71.687, 34.834, 99.631) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 13";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u13", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY)]));
    prog[] = "Körper Stufe 14";
    const A14 = id + "p2SchlauchEingangLoV6x12_a14";
    fCylinder(context, A14 + "s0", { "bottomCenter" : vector(-72.723, 35.383, 99.382) * millimeter, "topCenter" : vector(-69.482, 33.667, 99.962) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 14";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u14", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY)]));
    prog[] = "Körper Stufe 15";
    const A15 = id + "p2SchlauchEingangLoV6x12_a15";
    fCylinder(context, A15 + "s0", { "bottomCenter" : vector(-70.536, 34.225, 99.837) * millimeter, "topCenter" : vector(-67.26, 32.49, 100.031) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 15";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u15", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY)]));
    prog[] = "Körper Stufe 16";
    const A16 = id + "p2SchlauchEingangLoV6x12_a16";
    fCylinder(context, A16 + "s0", { "bottomCenter" : vector(-68.319, 33.051, 100) * millimeter, "topCenter" : vector(-59.738, 28.508, 100) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 16";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u16", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY)]));
    prog[] = "Körper Stufe 17";
    const A17 = id + "p2SchlauchEingangLoV6x12_a17";
    fCylinder(context, A17 + "s0", { "bottomCenter" : vector(-60.812, 29.044, 100) * millimeter, "topCenter" : vector(-57.61, 27.543, 100) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 17";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u17", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY)]));
    prog[] = "Körper Stufe 18";
    const A18 = id + "p2SchlauchEingangLoV6x12_a18";
    fCylinder(context, A18 + "s0", { "bottomCenter" : vector(-58.718, 27.998, 100) * millimeter, "topCenter" : vector(-55.386, 26.816, 100) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 18";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u18", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY)]));
    prog[] = "Körper Stufe 19";
    const A19 = id + "p2SchlauchEingangLoV6x12_a19";
    fCylinder(context, A19 + "s0", { "bottomCenter" : vector(-56.533, 27.162, 100) * millimeter, "topCenter" : vector(-53.101, 26.309, 100) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 19";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u19", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY)]));
    prog[] = "Körper Stufe 20";
    const A20 = id + "p2SchlauchEingangLoV6x12_a20";
    fCylinder(context, A20 + "s0", { "bottomCenter" : vector(-54.277, 26.541, 100) * millimeter, "topCenter" : vector(-50.779, 26.026, 100) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 20";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u20", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY)]));
    prog[] = "Körper Stufe 21";
    const A21 = id + "p2SchlauchEingangLoV6x12_a21";
    fCylinder(context, A21 + "s0", { "bottomCenter" : vector(-51.972, 26.143, 100) * millimeter, "topCenter" : vector(-48.44, 25.971, 100) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 21";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u21", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY)]));
    prog[] = "Körper Stufe 22";
    const A22 = id + "p2SchlauchEingangLoV6x12_a22";
    fCylinder(context, A22 + "s0", { "bottomCenter" : vector(-49.639, 26, 100) * millimeter, "topCenter" : vector(89.1, 26, 100) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 22";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u22", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY)]));
    prog[] = "Körper Stufe 23";
    const A23 = id + "p2SchlauchEingangLoV6x12_a23";
    fCylinder(context, A23 + "s0", { "bottomCenter" : vector(87.901, 26.019, 100.025) * millimeter, "topCenter" : vector(91.608, 25.9, 99.871) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 23";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u23", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY)]));
    prog[] = "Körper Stufe 24";
    const A24 = id + "p2SchlauchEingangLoV6x12_a24";
    fCylinder(context, A24 + "s0", { "bottomCenter" : vector(90.416, 25.977, 99.97) * millimeter, "topCenter" : vector(94.082, 25.621, 99.511) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 24";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u24", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY)]));
    prog[] = "Körper Stufe 25";
    const A25 = id + "p2SchlauchEingangLoV6x12_a25";
    fCylinder(context, A25 + "s0", { "bottomCenter" : vector(92.91, 25.774, 99.708) * millimeter, "topCenter" : vector(96.496, 25.185, 98.949) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 25";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u25", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY)]));
    prog[] = "Körper Stufe 26";
    const A26 = id + "p2SchlauchEingangLoV6x12_a26";
    fCylinder(context, A26 + "s0", { "bottomCenter" : vector(95.356, 25.412, 99.241) * millimeter, "topCenter" : vector(98.822, 24.597, 98.19) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 26";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u26", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY)]));
    prog[] = "Körper Stufe 27";
    const A27 = id + "p2SchlauchEingangLoV6x12_a27";
    fCylinder(context, A27 + "s0", { "bottomCenter" : vector(97.727, 24.896, 98.575) * millimeter, "topCenter" : vector(101.035, 23.863, 97.243) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 27";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u27", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY)]));
    prog[] = "Körper Stufe 28";
    const A28 = id + "p2SchlauchEingangLoV6x12_a28";
    fCylinder(context, A28 + "s0", { "bottomCenter" : vector(99.997, 24.231, 97.717) * millimeter, "topCenter" : vector(103.11, 22.992, 96.119) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 28";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u28", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY)]));
    prog[] = "Körper Stufe 29";
    const A29 = id + "p2SchlauchEingangLoV6x12_a29";
    fCylinder(context, A29 + "s0", { "bottomCenter" : vector(102.141, 23.424, 96.676) * millimeter, "topCenter" : vector(105.025, 21.992, 94.829) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 29";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u29", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY)]));
    prog[] = "Körper Stufe 30";
    const A30 = id + "p2SchlauchEingangLoV6x12_a30";
    fCylinder(context, A30 + "s0", { "bottomCenter" : vector(104.135, 22.484, 95.463) * millimeter, "topCenter" : vector(106.76, 20.876, 93.388) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 30";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u30", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY)]));
    prog[] = "Körper Stufe 31";
    const A31 = id + "p2SchlauchEingangLoV6x12_a31";
    fCylinder(context, A31 + "s0", { "bottomCenter" : vector(105.958, 21.421, 94.092) * millimeter, "topCenter" : vector(108.294, 19.654, 91.812) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 31";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u31", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY)]));
    prog[] = "Körper Stufe 32";
    const A32 = id + "p2SchlauchEingangLoV6x12_a32";
    fCylinder(context, A32 + "s0", { "bottomCenter" : vector(107.59, 20.248, 92.578) * millimeter, "topCenter" : vector(109.611, 18.341, 90.117) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 32";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u32", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY)]));
    prog[] = "Körper Stufe 33";
    const A33 = id + "p2SchlauchEingangLoV6x12_a33";
    fCylinder(context, A33 + "s0", { "bottomCenter" : vector(109.012, 18.977, 90.938) * millimeter, "topCenter" : vector(110.697, 16.951, 88.323) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 33";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u33", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY)]));
    prog[] = "Körper Stufe 34";
    const A34 = id + "p2SchlauchEingangLoV6x12_a34";
    fCylinder(context, A34 + "s0", { "bottomCenter" : vector(110.21, 17.621, 89.189) * millimeter, "topCenter" : vector(111.54, 15.498, 86.449) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 34";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u34", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY)]));
    prog[] = "Körper Stufe 35";
    const A35 = id + "p2SchlauchEingangLoV6x12_a35";
    fCylinder(context, A35 + "s0", { "bottomCenter" : vector(111.17, 16.196, 87.35) * millimeter, "topCenter" : vector(112.131, 14, 84.516) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 35";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u35", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY), qCreatedBy(A35, EntityType.BODY)]));
    prog[] = "Körper Stufe 36";
    const A36 = id + "p2SchlauchEingangLoV6x12_a36";
    fCylinder(context, A36 + "s0", { "bottomCenter" : vector(111.882, 14.718, 85.443) * millimeter, "topCenter" : vector(112.462, 12.472, 82.545) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 36";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u36", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY), qCreatedBy(A35, EntityType.BODY), qCreatedBy(A36, EntityType.BODY)]));
    prog[] = "Körper Stufe 37";
    const A37 = id + "p2SchlauchEingangLoV6x12_a37";
    fCylinder(context, A37 + "s0", { "bottomCenter" : vector(112.337, 13.202, 83.487) * millimeter, "topCenter" : vector(112.531, 10.931, 80.556) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 37";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u37", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY), qCreatedBy(A35, EntityType.BODY), qCreatedBy(A36, EntityType.BODY), qCreatedBy(A37, EntityType.BODY)]));
    prog[] = "Körper Stufe 38";
    const A38 = id + "p2SchlauchEingangLoV6x12_a38";
    fCylinder(context, A38 + "s0", { "bottomCenter" : vector(112.5, 11.666, 81.504) * millimeter, "topCenter" : vector(112.5, 1.839, 68.824) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 38";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u38", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY), qCreatedBy(A35, EntityType.BODY), qCreatedBy(A36, EntityType.BODY), qCreatedBy(A37, EntityType.BODY), qCreatedBy(A38, EntityType.BODY)]));
    prog[] = "Körper Stufe 39";
    const A39 = id + "p2SchlauchEingangLoV6x12_a39";
    fCylinder(context, A39 + "s0", { "bottomCenter" : vector(112.5, 2.597, 69.753) * millimeter, "topCenter" : vector(112.5, 0.231, 67.001) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 39";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u39", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY), qCreatedBy(A35, EntityType.BODY), qCreatedBy(A36, EntityType.BODY), qCreatedBy(A37, EntityType.BODY), qCreatedBy(A38, EntityType.BODY), qCreatedBy(A39, EntityType.BODY)]));
    prog[] = "Körper Stufe 40";
    const A40 = id + "p2SchlauchEingangLoV6x12_a40";
    fCylinder(context, A40 + "s0", { "bottomCenter" : vector(112.5, 1.058, 67.869) * millimeter, "topCenter" : vector(112.5, -1.574, 65.369) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 40";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u40", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY), qCreatedBy(A35, EntityType.BODY), qCreatedBy(A36, EntityType.BODY), qCreatedBy(A37, EntityType.BODY), qCreatedBy(A38, EntityType.BODY), qCreatedBy(A39, EntityType.BODY), qCreatedBy(A40, EntityType.BODY)]));
    prog[] = "Körper Stufe 41";
    const A41 = id + "p2SchlauchEingangLoV6x12_a41";
    fCylinder(context, A41 + "s0", { "bottomCenter" : vector(112.5, -0.665, 66.15) * millimeter, "topCenter" : vector(112.5, -3.536, 63.929) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 41";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u41", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY), qCreatedBy(A35, EntityType.BODY), qCreatedBy(A36, EntityType.BODY), qCreatedBy(A37, EntityType.BODY), qCreatedBy(A38, EntityType.BODY), qCreatedBy(A39, EntityType.BODY), qCreatedBy(A40, EntityType.BODY), qCreatedBy(A41, EntityType.BODY)]));
    prog[] = "Körper Stufe 42";
    const A42 = id + "p2SchlauchEingangLoV6x12_a42";
    fCylinder(context, A42 + "s0", { "bottomCenter" : vector(112.5, -2.552, 64.613) * millimeter, "topCenter" : vector(112.5, -5.633, 62.695) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 42";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u42", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY), qCreatedBy(A35, EntityType.BODY), qCreatedBy(A36, EntityType.BODY), qCreatedBy(A37, EntityType.BODY), qCreatedBy(A38, EntityType.BODY), qCreatedBy(A39, EntityType.BODY), qCreatedBy(A40, EntityType.BODY), qCreatedBy(A41, EntityType.BODY), qCreatedBy(A42, EntityType.BODY)]));
    prog[] = "Körper Stufe 43";
    const A43 = id + "p2SchlauchEingangLoV6x12_a43";
    fCylinder(context, A43 + "s0", { "bottomCenter" : vector(112.5, -4.585, 63.276) * millimeter, "topCenter" : vector(112.5, -7.844, 61.678) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 43";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u43", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY), qCreatedBy(A35, EntityType.BODY), qCreatedBy(A36, EntityType.BODY), qCreatedBy(A37, EntityType.BODY), qCreatedBy(A38, EntityType.BODY), qCreatedBy(A39, EntityType.BODY), qCreatedBy(A40, EntityType.BODY), qCreatedBy(A41, EntityType.BODY), qCreatedBy(A42, EntityType.BODY), qCreatedBy(A43, EntityType.BODY)]));
    prog[] = "Körper Stufe 44";
    const A44 = id + "p2SchlauchEingangLoV6x12_a44";
    fCylinder(context, A44 + "s0", { "bottomCenter" : vector(112.5, -6.742, 62.151) * millimeter, "topCenter" : vector(112.5, -10.146, 60.891) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 44";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u44", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY), qCreatedBy(A35, EntityType.BODY), qCreatedBy(A36, EntityType.BODY), qCreatedBy(A37, EntityType.BODY), qCreatedBy(A38, EntityType.BODY), qCreatedBy(A39, EntityType.BODY), qCreatedBy(A40, EntityType.BODY), qCreatedBy(A41, EntityType.BODY), qCreatedBy(A42, EntityType.BODY), qCreatedBy(A43, EntityType.BODY), qCreatedBy(A44, EntityType.BODY)]));
    prog[] = "Körper Stufe 45";
    const A45 = id + "p2SchlauchEingangLoV6x12_a45";
    fCylinder(context, A45 + "s0", { "bottomCenter" : vector(112.5, -9.003, 61.25) * millimeter, "topCenter" : vector(112.5, -12.517, 60.34) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 45";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u45", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY), qCreatedBy(A35, EntityType.BODY), qCreatedBy(A36, EntityType.BODY), qCreatedBy(A37, EntityType.BODY), qCreatedBy(A38, EntityType.BODY), qCreatedBy(A39, EntityType.BODY), qCreatedBy(A40, EntityType.BODY), qCreatedBy(A41, EntityType.BODY), qCreatedBy(A42, EntityType.BODY), qCreatedBy(A43, EntityType.BODY), qCreatedBy(A44, EntityType.BODY), qCreatedBy(A45, EntityType.BODY)]));
    prog[] = "Körper Stufe 46";
    const A46 = id + "p2SchlauchEingangLoV6x12_a46";
    fCylinder(context, A46 + "s0", { "bottomCenter" : vector(112.5, -11.343, 60.581) * millimeter, "topCenter" : vector(112.5, -14.93, 60.032) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 46";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u46", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY), qCreatedBy(A35, EntityType.BODY), qCreatedBy(A36, EntityType.BODY), qCreatedBy(A37, EntityType.BODY), qCreatedBy(A38, EntityType.BODY), qCreatedBy(A39, EntityType.BODY), qCreatedBy(A40, EntityType.BODY), qCreatedBy(A41, EntityType.BODY), qCreatedBy(A42, EntityType.BODY), qCreatedBy(A43, EntityType.BODY), qCreatedBy(A44, EntityType.BODY), qCreatedBy(A45, EntityType.BODY), qCreatedBy(A46, EntityType.BODY)]));
    prog[] = "Körper Stufe 47";
    const A47 = id + "p2SchlauchEingangLoV6x12_a47";
    fCylinder(context, A47 + "s0", { "bottomCenter" : vector(112.5, -13.738, 60.153) * millimeter, "topCenter" : vector(112.5, -17.363, 59.97) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 47";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u47", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY), qCreatedBy(A35, EntityType.BODY), qCreatedBy(A36, EntityType.BODY), qCreatedBy(A37, EntityType.BODY), qCreatedBy(A38, EntityType.BODY), qCreatedBy(A39, EntityType.BODY), qCreatedBy(A40, EntityType.BODY), qCreatedBy(A41, EntityType.BODY), qCreatedBy(A42, EntityType.BODY), qCreatedBy(A43, EntityType.BODY), qCreatedBy(A44, EntityType.BODY), qCreatedBy(A45, EntityType.BODY), qCreatedBy(A46, EntityType.BODY), qCreatedBy(A47, EntityType.BODY)]));
    prog[] = "Körper Stufe 48";
    const A48 = id + "p2SchlauchEingangLoV6x12_a48";
    fCylinder(context, A48 + "s0", { "bottomCenter" : vector(112.5, -16.164, 60) * millimeter, "topCenter" : vector(112.5, -36, 60) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 48";
    unionAll(context, id + "p2SchlauchEingangLoV6x12_u48", qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY), qCreatedBy(A35, EntityType.BODY), qCreatedBy(A36, EntityType.BODY), qCreatedBy(A37, EntityType.BODY), qCreatedBy(A38, EntityType.BODY), qCreatedBy(A39, EntityType.BODY), qCreatedBy(A40, EntityType.BODY), qCreatedBy(A41, EntityType.BODY), qCreatedBy(A42, EntityType.BODY), qCreatedBy(A43, EntityType.BODY), qCreatedBy(A44, EntityType.BODY), qCreatedBy(A45, EntityType.BODY), qCreatedBy(A46, EntityType.BODY), qCreatedBy(A47, EntityType.BODY), qCreatedBy(A48, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY), qCreatedBy(A1, EntityType.BODY), qCreatedBy(A2, EntityType.BODY), qCreatedBy(A3, EntityType.BODY), qCreatedBy(A4, EntityType.BODY), qCreatedBy(A5, EntityType.BODY), qCreatedBy(A6, EntityType.BODY), qCreatedBy(A7, EntityType.BODY), qCreatedBy(A8, EntityType.BODY), qCreatedBy(A9, EntityType.BODY), qCreatedBy(A10, EntityType.BODY), qCreatedBy(A11, EntityType.BODY), qCreatedBy(A12, EntityType.BODY), qCreatedBy(A13, EntityType.BODY), qCreatedBy(A14, EntityType.BODY), qCreatedBy(A15, EntityType.BODY), qCreatedBy(A16, EntityType.BODY), qCreatedBy(A17, EntityType.BODY), qCreatedBy(A18, EntityType.BODY), qCreatedBy(A19, EntityType.BODY), qCreatedBy(A20, EntityType.BODY), qCreatedBy(A21, EntityType.BODY), qCreatedBy(A22, EntityType.BODY), qCreatedBy(A23, EntityType.BODY), qCreatedBy(A24, EntityType.BODY), qCreatedBy(A25, EntityType.BODY), qCreatedBy(A26, EntityType.BODY), qCreatedBy(A27, EntityType.BODY), qCreatedBy(A28, EntityType.BODY), qCreatedBy(A29, EntityType.BODY), qCreatedBy(A30, EntityType.BODY), qCreatedBy(A31, EntityType.BODY), qCreatedBy(A32, EntityType.BODY), qCreatedBy(A33, EntityType.BODY), qCreatedBy(A34, EntityType.BODY), qCreatedBy(A35, EntityType.BODY), qCreatedBy(A36, EntityType.BODY), qCreatedBy(A37, EntityType.BODY), qCreatedBy(A38, EntityType.BODY), qCreatedBy(A39, EntityType.BODY), qCreatedBy(A40, EntityType.BODY), qCreatedBy(A41, EntityType.BODY), qCreatedBy(A42, EntityType.BODY), qCreatedBy(A43, EntityType.BODY), qCreatedBy(A44, EntityType.BODY), qCreatedBy(A45, EntityType.BODY), qCreatedBy(A46, EntityType.BODY), qCreatedBy(A47, EntityType.BODY), qCreatedBy(A48, EntityType.BODY)]), "Schlauch Eingang lo (6/12, R 24, 309 mm)", color(0.45, 0.68, 0.92));
}

function p2_p2SchlauchQvLoObenV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2SchlauchQvLoObenV6x12_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(21.5, -42, 86.5) * millimeter, "topCenter" : vector(98.5, -42, 86.5) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2SchlauchQvLoObenV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch QV lo oben (6/12, R 24, 77 mm)", color(0.45, 0.68, 0.92));
}

function p2_p2SchlauchQvLoUntenV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2SchlauchQvLoUntenV6x12_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(21.5, -42, 37.5) * millimeter, "topCenter" : vector(98.5, -42, 37.5) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2SchlauchQvLoUntenV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch QV lo unten (6/12, R 24, 77 mm)", color(0.45, 0.68, 0.92));
}

function p2_p2SchlauchAblassLoV6x12(context is Context, id is Id, prog is box)
{
    prog[] = "Körper Stufe 0";
    const A0 = id + "p2SchlauchAblassLoV6x12_a0";
    fCylinder(context, A0 + "s0", { "bottomCenter" : vector(7.5, -36, 75) * millimeter, "topCenter" : vector(7.5, 56.2, 75) * millimeter, "radius" : 6 * millimeter });
    prog[] = "Vereinigen Stufe 0";
    unionAll(context, id + "p2SchlauchAblassLoV6x12_u0", qUnion([qCreatedBy(A0, EntityType.BODY)]));
    prog[] = "Name/Farbe";
    finishPart(context, qUnion([qCreatedBy(A0, EntityType.BODY)]), "Schlauch Ablass lo (6/12, R 24, 92 mm)", color(0.45, 0.68, 0.92));
}

export enum ProduktkastenV2Variante
{
    annotation { "Name" : "8 x 14" }
    V8X14,
    annotation { "Name" : "6 x 12" }
    V6X12
}

annotation { "Feature Type Name" : "Produktkasten V2 Tandem flach (Schlauch 6x12 / 8x14)" }
export const produktkastenV2 = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Schlauch innen" }
        definition.variante is ProduktkastenV2Variante;
    }
    {
        const prog = new box("");
        var failed = [];
        var okCount = 0;
        try
        {
            p2_p2WanneL(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2WanneL @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2WanneR(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2WanneR @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2RahmenL(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2RahmenL @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2RahmenR(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2RahmenR @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2KlappeAuf(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2KlappeAuf @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2Scharnier1Auf(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2Scharnier1Auf @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2Scharnier2Auf(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2Scharnier2Auf @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2DisplayAuf(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2DisplayAuf @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2DisplaySteckerAuf(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2DisplaySteckerAuf @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2Wandler5V(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2Wandler5V @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2Buchse12V(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2Buchse12V @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2Wago1(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2Wago1 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2Wago2(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2Wago2 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2Pi(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2Pi @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2Pico(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2Pico @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2QVLPlatte(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2QVLPlatte @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2QVLAmbossO(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2QVLAmbossO @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2QVLAmbossU(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2QVLAmbossU @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2QVLSteg(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2QVLSteg @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2QVLWelle(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2QVLWelle @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2QVLRing(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2QVLRing @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2QVLHuelse(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2QVLHuelse @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2QVLHohlrad(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2QVLHohlrad @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2QVLRitzel(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2QVLRitzel @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2QVLGetriebeplatte(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2QVLGetriebeplatte @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2QVLL6203H(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2QVLL6203H @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2QVLL6203V(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2QVLL6203V @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2QVLL6200(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2QVLL6200 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2QVLM8(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2QVLM8 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2QVLNema(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2QVLNema @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2RiegelUL(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2RiegelUL @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2RiegelOL(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2RiegelOL @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2QVRPlatte(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2QVRPlatte @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2QVRAmbossO(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2QVRAmbossO @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2QVRAmbossU(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2QVRAmbossU @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2QVRSteg(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2QVRSteg @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2QVRWelle(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2QVRWelle @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2QVRRing(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2QVRRing @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2QVRHuelse(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2QVRHuelse @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2QVRHohlrad(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2QVRHohlrad @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2QVRRitzel(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2QVRRitzel @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2QVRGetriebeplatte(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2QVRGetriebeplatte @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2QVRL6203H(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2QVRL6203H @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2QVRL6203V(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2QVRL6203V @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2QVRL6200(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2QVRL6200 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2QVRM8(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2QVRM8 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2QVRNema(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2QVRNema @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2RiegelUR(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2RiegelUR @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2RiegelOR(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2RiegelOR @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2OCSHalterMix(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2OCSHalterMix @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2OCSMix(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2OCSMix @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2OCSHalterHi(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2OCSHalterHi @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2OCSHi(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2OCSHi @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2OCSHalterLo(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2OCSHalterLo @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2OCSLo(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2OCSLo @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2Traeger(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2Traeger @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2Sammler(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2Sammler @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2SchlauchSteigleitungHi(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2SchlauchSteigleitungHi @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2SchlauchHiSammler(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2SchlauchHiSammler @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2SchlauchSteigleitungLo(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2SchlauchSteigleitungLo @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2SchlauchLoSammler(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2SchlauchLoSammler @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2SchlauchSammlerMix(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2SchlauchSammlerMix @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2SchlauchMixPatient(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2SchlauchMixPatient @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V8X14)
        try
        {
            p2_p2BlendeEingangV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2BlendeEingangV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V8X14)
        try
        {
            p2_p2BlendeAblassV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2BlendeAblassV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        try
        {
            p2_p2BlendePatient(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2BlendePatient @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V8X14)
        try
        {
            p2_p2SplitterHiV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2SplitterHiV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V8X14)
        try
        {
            p2_p2WAblassHiV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2WAblassHiV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V8X14)
        try
        {
            p2_p2WZufuhrHiV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2WZufuhrHiV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V8X14)
        try
        {
            p2_p2SplitterLoV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2SplitterLoV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V8X14)
        try
        {
            p2_p2WAblassLoV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2WAblassLoV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V8X14)
        try
        {
            p2_p2WZufuhrLoV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2WZufuhrLoV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V8X14)
        try
        {
            p2_p2SchlauchEingangHiV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2SchlauchEingangHiV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V8X14)
        try
        {
            p2_p2SchlauchQvHiObenV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2SchlauchQvHiObenV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V8X14)
        try
        {
            p2_p2SchlauchQvHiUntenV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2SchlauchQvHiUntenV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V8X14)
        try
        {
            p2_p2SchlauchAblassHiV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2SchlauchAblassHiV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V8X14)
        try
        {
            p2_p2SchlauchEingangLoV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2SchlauchEingangLoV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V8X14)
        try
        {
            p2_p2SchlauchQvLoObenV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2SchlauchQvLoObenV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V8X14)
        try
        {
            p2_p2SchlauchQvLoUntenV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2SchlauchQvLoUntenV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V8X14)
        try
        {
            p2_p2SchlauchAblassLoV8x14(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2SchlauchAblassLoV8x14 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V6X12)
        try
        {
            p2_p2BlendeEingangV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2BlendeEingangV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V6X12)
        try
        {
            p2_p2BlendeAblassV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2BlendeAblassV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V6X12)
        try
        {
            p2_p2SplitterHiV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2SplitterHiV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V6X12)
        try
        {
            p2_p2WAblassHiV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2WAblassHiV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V6X12)
        try
        {
            p2_p2WZufuhrHiV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2WZufuhrHiV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V6X12)
        try
        {
            p2_p2SplitterLoV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2SplitterLoV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V6X12)
        try
        {
            p2_p2WAblassLoV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2WAblassLoV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V6X12)
        try
        {
            p2_p2WZufuhrLoV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2WZufuhrLoV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V6X12)
        try
        {
            p2_p2SchlauchEingangHiV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2SchlauchEingangHiV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V6X12)
        try
        {
            p2_p2SchlauchQvHiObenV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2SchlauchQvHiObenV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V6X12)
        try
        {
            p2_p2SchlauchQvHiUntenV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2SchlauchQvHiUntenV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V6X12)
        try
        {
            p2_p2SchlauchAblassHiV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2SchlauchAblassHiV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V6X12)
        try
        {
            p2_p2SchlauchEingangLoV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2SchlauchEingangLoV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V6X12)
        try
        {
            p2_p2SchlauchQvLoObenV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2SchlauchQvLoObenV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V6X12)
        try
        {
            p2_p2SchlauchQvLoUntenV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2SchlauchQvLoUntenV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (definition.variante == ProduktkastenV2Variante.V6X12)
        try
        {
            p2_p2SchlauchAblassLoV6x12(context, id, prog);
            okCount += 1;
        }
        catch (error)
        {
            failed = append(failed, "p2SchlauchAblassLoV6x12 @ " ~ prog[] ~ " -> " ~ toString(error));
        }
        if (size(failed) > 0)
        {
            var msg = "OK: " ~ toString(okCount) ~ " von 96 Teilen. Fehler: ";
            for (var s in failed)
                msg = msg ~ s ~ " || ";
            reportFeatureWarning(context, id, msg);
        }
    });

