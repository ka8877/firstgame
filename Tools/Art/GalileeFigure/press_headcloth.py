"""Cut the traveling veil close at the nape and release its pleats over one shoulder."""
import numpy as np


def ease(low, high, x):
    t = np.clip((x-low) / (high-low), 0, 1)
    return t*t*(3-2*t)


def press(points, lower, upper, crown):
    x, y, z = points.T
    h = (y - lower) / (upper - lower)
    shoulder = 1 - ease(.12, .57, h)
    radius = np.hypot(x, z - crown)
    sin = x / np.maximum(.001, radius)
    cos = (z - crown) / np.maximum(.001, radius)
    theta = np.arctan2(x, z - crown)
    near_edge = ease(.12,.77,cos)
    cheek = ease(.37,.61,h) * (1-ease(.78,.93,h))
    # Shorten the overhang at the back. Moving the lower outer points inward
    # leaves the draped front edges and the fitted hair clearance independent.
    dx = -.108*x*shoulder
    dz = -.172*(z-crown)*shoulder*(1-near_edge)
    # Release a gathered end from one shoulder. Pleat depth fades towards
    # the crown; both selvedges inherit the exact displacement of the cloth.
    dy = shoulder * (.019*sin + .012*near_edge)
    fan = np.sin(5*theta + h*2.6 + .55*np.sin(2*theta))
    fan += .43*np.sin(10*theta-h*2.0+.25)
    depth = (.0033 + .0043*shoulder) * (1-ease(.68,.94,h)) * ease(.018,.052,radius)
    dx += depth * fan * sin + .004*cheek*near_edge*sin
    dz += depth * fan * cos - .011*cheek*near_edge
    return points + np.column_stack((dx,dy,dz))


def press_whole(points, veil, border):
    cloth = points[veil]
    lower, upper = np.percentile(cloth[:,1], [1,100])
    crown = np.median(cloth[cloth[:,1] > upper-.012,2])
    mask = veil | border
    points[mask] = press(points[mask], lower, upper, crown)
    return lower, upper, crown
