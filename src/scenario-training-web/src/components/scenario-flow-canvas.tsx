"use client";

import { useEffect, useMemo } from "react";
import { Box, Chip, Paper, Stack, Typography } from "@mui/material";
import {
  Background,
  BaseEdge,
  Controls,
  EdgeLabelRenderer,
  Handle,
  MarkerType,
  MiniMap,
  Position,
  ReactFlow,
  getBezierPath,
  useEdgesState,
  useNodesState,
  type Connection,
  type Edge,
  type EdgeProps,
  type Node,
  type NodeProps,
} from "@xyflow/react";

export type FlowState = {
  id?: string;
  name?: string;
  objective?: string;
  type?: string;
  interaction?: { mode?: string };
  aiPersona?: { emotion?: string };
};
export type FlowTransition = {
  id?: string;
  fromStateId?: string;
  toStateId?: string;
  condition?: { type?: string; minimumScore?: number };
};
type StateNode = Node<{ state: FlowState; selected?: boolean }, "stateNode">;
type TransitionEdge = Edge<
  { conditionType?: string; minimumScore?: number },
  "transitionEdge"
>;

function StateNodeCard({ data }: NodeProps<StateNode>) {
  const state = data.state;
  return (
    <Paper
      elevation={data.selected ? 5 : 1}
      sx={{
        width: 220,
        border: 2,
        borderColor: data.selected ? "primary.main" : "divider",
        borderRadius: 2,
        overflow: "hidden",
      }}
    >
      <Handle type="target" position={Position.Left} />
      <Box
        sx={{
          bgcolor: data.selected ? "primary.main" : "grey.100",
          color: data.selected ? "primary.contrastText" : "text.secondary",
          px: 1.25,
          py: 0.6,
        }}
      >
        <Typography variant="caption">{state.id || "Unnamed state"}</Typography>
      </Box>
      <Box sx={{ p: 1.25 }}>
        <Typography variant="subtitle2">
          {state.name || "Unnamed state"}
        </Typography>
        <Typography
          variant="body2"
          color="text.secondary"
          sx={{ mt: 0.75, minHeight: 40 }}
        >
          {state.objective || "No objective defined."}
        </Typography>
        <Stack direction="row" spacing={0.5} sx={{ mt: 1, flexWrap: "wrap" }}>
          <Chip
            size="small"
            label={state.interaction?.mode || state.type || "interaction"}
          />
          <Chip
            size="small"
            color="secondary"
            label={state.aiPersona?.emotion || "Customer"}
          />
        </Stack>
      </Box>
      {state.id !== "END" && <Handle type="source" position={Position.Right} />}
    </Paper>
  );
}

const nodeTypes = { stateNode: StateNodeCard };
function TransitionEdgeLabel({
  id,
  sourceX,
  sourceY,
  targetX,
  targetY,
  sourcePosition,
  targetPosition,
  markerEnd,
  data,
}: EdgeProps<TransitionEdge>) {
  const [path, labelX, labelY] = getBezierPath({
    sourceX,
    sourceY,
    targetX,
    targetY,
    sourcePosition,
    targetPosition,
  });
  const stopCanvas = (event: React.SyntheticEvent) => event.stopPropagation();
  const updateScore = (value: string) => {
    const minimumScore = Number(value);
    if (
      Number.isFinite(minimumScore) &&
      minimumScore >= 0 &&
      minimumScore <= 100
    )
      window.dispatchEvent(
        new CustomEvent("scenario-flow-update-transition", {
          detail: { id, minimumScore },
        }),
      );
  };
  return (
    <>
      <BaseEdge
        path={path}
        markerEnd={markerEnd}
        style={{ stroke: "#28775f", strokeWidth: 2 }}
      />
      <EdgeLabelRenderer>
        <div
          className="nodrag nopan"
          onPointerDown={stopCanvas}
          onMouseDown={stopCanvas}
          style={{
            position: "absolute",
            transform: `translate(-50%, -50%) translate(${labelX}px,${labelY}px)`,
            pointerEvents: "all",
            zIndex: 20,
            display: "flex",
            alignItems: "center",
            gap: 4,
            padding: "4px 6px",
            border: "1px solid #b8c8d8",
            borderRadius: 6,
            background: "#fff",
            fontSize: 11,
            color: "#36506f",
          }}
        >
          <span title={data?.conditionType || "transition"}>Minimum score</span>
          <input
            aria-label={`Minimum score threshold for ${id}`}
            title="Set a score from 0 to 100"
            type="number"
            min="0"
            max="100"
            value={data?.minimumScore ?? 70}
            onChange={(event) => updateScore(event.target.value)}
            onKeyDown={stopCanvas}
            style={{
              width: 44,
              border: "1px solid #c7d2de",
              borderRadius: 3,
              padding: "2px 3px",
              fontSize: 11,
            }}
          />
          <button
            type="button"
            title="Delete this transition"
            aria-label={`Delete transition ${id}`}
            onPointerDown={stopCanvas}
            onClick={(event) => {
              event.stopPropagation();
              window.dispatchEvent(
                new CustomEvent("scenario-flow-delete-transition", {
                  detail: { id },
                }),
              );
            }}
            style={{
              border: 0,
              color: "#a51d24",
              background: "transparent",
              cursor: "pointer",
              fontSize: 16,
              lineHeight: 1,
            }}
          >
            ×
          </button>
        </div>
      </EdgeLabelRenderer>
    </>
  );
}
const edgeTypes = { transitionEdge: TransitionEdgeLabel };
const nodePosition = (index: number) => ({
  x: (index % 3) * 290,
  y: Math.floor(index / 3) * 230,
});

export type CanvasPosition = { x: number; y: number };

export default function ScenarioFlowCanvas({
  states,
  transitions,
  positions = {},
  selectedId,
  onSelect,
  onPositionsChange,
  onConnect,
}: {
  states: FlowState[];
  transitions: FlowTransition[];
  positions?: Record<string, CanvasPosition>;
  selectedId?: string;
  onSelect: (stateId: string) => void;
  onPositionsChange?: (positions: Record<string, CanvasPosition>) => void;
  onConnect?: (connection: Connection) => void;
}) {
  const graph = useMemo(() => {
    const nodes: StateNode[] = states.map((state, index) => ({
      id: state.id || `state-${index}`,
      type: "stateNode",
      position: positions[state.id || `state-${index}`] || nodePosition(index),
      data: { state, selected: state.id === selectedId },
    }));
    const hasTerminalTransition = transitions.some(
      (transition) => transition.toStateId === "END",
    );
    if (hasTerminalTransition)
      nodes.push({
        id: "END",
        type: "stateNode",
        position: positions.END || nodePosition(states.length),
        data: {
          state: {
            id: "END",
            name: "Scenario complete",
            objective: "Terminal state",
          },
        },
      });
    const known = new Set(nodes.map((node) => node.id));
    const edges: TransitionEdge[] = transitions
      .filter(
        (item) =>
          item.fromStateId &&
          item.toStateId &&
          known.has(item.fromStateId) &&
          known.has(item.toStateId),
      )
      .map((transition, index) => ({
        id: transition.id || `transition-${index}`,
        type: "transitionEdge",
        source: transition.fromStateId!,
        target: transition.toStateId!,
        markerEnd: { type: MarkerType.ArrowClosed },
        animated: transition.condition?.type === "score_threshold",
        data: {
          conditionType: transition.condition?.type,
          minimumScore: transition.condition?.minimumScore,
        },
      }));
    return { nodes, edges };
  }, [states, transitions, positions, selectedId]);
  const [nodes, setNodes, onNodesChange] = useNodesState(graph.nodes);
  const [edges, setEdges, onEdgesChange] = useEdgesState(graph.edges);
  useEffect(() => {
    setNodes(graph.nodes);
    setEdges(graph.edges);
  }, [graph, setEdges, setNodes]);
  function savePositions() {
    if (!onPositionsChange) return;
    onPositionsChange(
      Object.fromEntries(nodes.map((node) => [node.id, node.position])),
    );
  }
  function connect(connection: Connection) {
    if (onConnect) onConnect(connection);
    else
      window.dispatchEvent(
        new CustomEvent("scenario-flow-connect", { detail: connection }),
      );
  }
  return (
    <Box
      sx={{
        height: 620,
        border: 1,
        borderColor: "divider",
        borderRadius: 2,
        overflow: "hidden",
        bgcolor: "grey.50",
      }}
    >
      <ReactFlow
        nodes={nodes}
        edges={edges}
        nodeTypes={nodeTypes}
        edgeTypes={edgeTypes}
        onNodesChange={onNodesChange}
        onEdgesChange={onEdgesChange}
        onNodeClick={(_, node) => node.id !== "END" && onSelect(node.id)}
        onNodeDragStop={savePositions}
        onConnect={connect}
        fitView
        minZoom={0.2}
        maxZoom={1.8}
        nodesConnectable
        edgesReconnectable={false}
        proOptions={{ hideAttribution: true }}
      >
        <Background gap={18} size={1} />
        <MiniMap pannable zoomable />
        <Controls showInteractive={false} />
      </ReactFlow>
    </Box>
  );
}
