resource "aws_cloudwatch_log_group" "app" {
  name              = "/ecs/${var.prefix}"
  retention_in_days = 14
}

resource "aws_ecs_task_definition" "faragate" {
  family                   = "${var.prefix}-task"
  requires_compatibilities = ["FARGATE"]
  network_mode             = "awsvpc"
  cpu                      = var.task_cpu #On level of faragate created VM
  memory                   = var.task_memory
  execution_role_arn       = var.execution_role_arn
  task_role_arn            = var.task_role_arn

  container_definitions = jsonencode([
    {
      name      = local.container_name
      image     = var.image
      essential = true

      portMappings = [for p in distinct(values(var.routes)) : { containerPort = p }]

      logConfiguration = {
        logDriver = "awslogs"
        options = {
          awslogs-group         = aws_cloudwatch_log_group.app.name
          awslogs-region        = "us-east-1"
          awslogs-stream-prefix = "ecs"
        }
      }

      environment = [
        { name = "ASPNETCORE_HTTP_PORTS", value = join(";", distinct(values(var.routes))) },
        { name = "ASPNETCORE_ENVIRONMENT", value = var.environment },
        { name = "AppConfig__ApplicationId", value = var.appConfigApplicationId },
        { name = "AppConfig__EnvironmentId", value = var.appConfigEnvironmentId },
        { name = "AppConfig__ProfileId", value = var.appConfigProfileId },
        { name = "Database__Username", value = var.databaseUser },
      ]
      secrets = [
        { name = "Database__Password", valueFrom = var.db_password_secret_arn }
      ]

    }
  ])
}

resource "aws_ecs_cluster" "cluster" {
  name = "${var.prefix}-cluster"

  setting {
    name  = "containerInsights"
    value = "enabled"
  }
}


resource "aws_ecs_service" "service" {
  name            = "${var.prefix}-service"
  cluster         = aws_ecs_cluster.cluster.id
  task_definition = aws_ecs_task_definition.faragate.arn
  desired_count   = var.task_count
  launch_type     = "FARGATE"

   lifecycle {
    ignore_changes = [task_definition, desired_count]
  }

  availability_zone_rebalancing = "ENABLED"

# ECS registers that task in each of these target groups, and removes it when the task stops
  dynamic "load_balancer" {
    for_each = var.routes
    content {
      target_group_arn = aws_lb_target_group.app[load_balancer.key].arn
      container_name   = local.container_name
      container_port   = load_balancer.value
    }
  }
  # For 60 seconds after a task starts, ECS ignores unhealthy health check results and won't kill the task because of them
  health_check_grace_period_seconds = 60
  depends_on                        = [aws_lb_listener.http]


  network_configuration {
    subnets          = var.app_subnets_id
    security_groups  = [var.app_security_group_id]
    assign_public_ip = var.task_publicity
  }
}


resource "aws_appautoscaling_target" "ecs" {
  service_namespace  = "ecs"
  scalable_dimension = "ecs:service:DesiredCount"
  resource_id        = "service/${aws_ecs_cluster.cluster.name}/${aws_ecs_service.service.name}"
  min_capacity       = var.autoscaling_min_capacity
  max_capacity       = var.autoscaling_max_capacity
}


resource "aws_appautoscaling_policy" "cpu" {
  name               = "${var.prefix}-cpu-autoscaling"
  policy_type        = "TargetTrackingScaling"
  service_namespace  = aws_appautoscaling_target.ecs.service_namespace
  scalable_dimension = aws_appautoscaling_target.ecs.scalable_dimension
  resource_id        = aws_appautoscaling_target.ecs.resource_id

  target_tracking_scaling_policy_configuration {
    predefined_metric_specification {
      predefined_metric_type = "ECSServiceAverageCPUUtilization"
    }
    target_value       = var.target_Cpu_percent
    scale_out_cooldown = var.scale_out_cooldown
    scale_in_cooldown  = var.scale_in_cooldown
  }
}


####### Load Balancer #############

resource "aws_lb" "alb" {
  name               = "${var.prefix}-alb"
  load_balancer_type = "application"
  internal           = false
  subnets            = var.public_subnets_ids
  security_groups    = [var.alb_security_group_id]
}

resource "aws_lb_target_group" "app" {
  for_each    = var.routes
  name        = "${var.prefix}-tg${each.key}"
  port        = each.value
  protocol    = var.tg_protocol
  vpc_id      = var.vpc_id
  target_type = "ip" # nessary for Fargate

  health_check {
    path    = var.alb_healthcheck_path
    matcher = var.alb_healthcheck_statuscode
  }
}

resource "aws_lb_listener" "http" {
  for_each          = var.routes
  load_balancer_arn = aws_lb.alb.arn
  port              = tonumber(each.key)
  protocol          = var.alb_listen_protocol
  default_action {
    type             = "forward"
    target_group_arn = aws_lb_target_group.app[each.key].arn
  }
}