output "alb_urls" {
  value = [
    for port in keys(var.routes) :
    "${lower(var.alb_listen_protocol)}://${aws_lb.alb.dns_name}:${port}"
  ]
}


output "task_family" {
  value = aws_ecs_task_definition.faragate.family
}

output "container_name" {
  value = jsondecode(aws_ecs_task_definition.faragate.container_definitions)[0].name
}

output "ecs_cluster_name" {
  value = aws_ecs_cluster.cluster.name
}

output "ecs_service_name" {
  value = aws_ecs_service.service.name
}